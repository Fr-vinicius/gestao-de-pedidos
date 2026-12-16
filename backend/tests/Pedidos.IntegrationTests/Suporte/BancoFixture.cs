using System.Globalization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;
using Pedidos.Infrastructure.Mensageria;
using Pedidos.Infrastructure.Persistencia;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// Postgres e RabbitMQ descartáveis, montados como os do compose: os três usuários do banco saem do
/// mesmo script de inicialização, as migrations são aplicadas do zero com o usuário dono, e a
/// topologia do broker é declarada pela própria aplicação.
/// </summary>
public sealed class BancoFixture : IAsyncLifetime
{
    /// <summary>
    /// As filas de retry dos testes esperam milissegundos, e não 5, 15 e 45 segundos. O tempo fica gravado
    /// na fila, então todo mundo que declara a topologia neste broker usa estas mesmas esperas.
    /// </summary>
    public static readonly IReadOnlyList<TimeSpan> EsperasDeRetry =
        [TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(300)];

    private const string ImagemDoBroker = "rabbitmq:4-management-alpine";
    private const string UsuarioDoBroker = "pedidos";

    // Senhas de contêineres que nascem e morrem com a execução dos testes.
    private const string SenhaDoBroker = "teste-broker";
    private const string SenhaDoSuperusuario = "teste-superusuario";
    private const string SenhaDoDono = "teste-dono";
    private const string SenhaDaAplicacao = "teste-aplicacao";
    private const string SenhaDoPublicador = "teste-publicador";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("pedidos")
        .WithUsername("postgres")
        .WithPassword(SenhaDoSuperusuario)
        .WithEnvironment("POSTGRES_OWNER_PASSWORD", SenhaDoDono)
        .WithEnvironment("POSTGRES_APP_PASSWORD", SenhaDaAplicacao)
        .WithEnvironment("POSTGRES_OUTBOX_PASSWORD", SenhaDoPublicador)
        .WithResourceMapping(
            FilePath.Of(Path.Combine(AppContext.BaseDirectory, "Suporte", "01-usuarios.sh")),
            DirectoryPath.Of("/docker-entrypoint-initdb.d/"),
            fileMode: Unix.FileMode755)
        .Build();

    private readonly RabbitMqContainer _rabbitMq = CriarBroker();

    /// <summary>Ignora o RLS. Serve para preparar e conferir dados por fora da aplicação.</summary>
    public string ConexaoDoSuperusuario => _postgres.GetConnectionString();

    public string ConexaoDoDono => ConexaoDe("pedidos_owner", SenhaDoDono);

    public string ConexaoDaAplicacao => ConexaoDe("pedidos_app", SenhaDaAplicacao);

    public string ConexaoDoPublicador => ConexaoDe("pedidos_outbox", SenhaDoPublicador);

    /// <summary>O broker da coleção. Os testes que derrubam o broker usam um só deles (<see cref="CriarBroker"/>).</summary>
    public OpcoesDoRabbitMq Broker => BrokerDe(_rabbitMq);

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());

        await using var contexto = PedidosDbContextFactory.Criar(ConexaoDoDono);
        await contexto.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await _rabbitMq.DisposeAsync();
    }

    /// <summary>
    /// Um broker descartável, igual ao da coleção, para o teste que precisa derrubá-lo. Com a porta fixa
    /// no host, ele pode ser parado e iniciado de novo no mesmo endereço, como o broker do compose.
    /// </summary>
    public static RabbitMqContainer CriarBroker(int? portaNoHost = null)
    {
        // Pronto é aceitar conexão agora, e não uma linha de log que pode ser da subida anterior.
        var construtor = new RabbitMqBuilder(ImagemDoBroker)
            .WithUsername(UsuarioDoBroker)
            .WithPassword(SenhaDoBroker)
            .WithWaitStrategy(Wait.ForUnixContainer().AddCustomWaitStrategy(new BrokerAceitaConexao(UsuarioDoBroker, SenhaDoBroker)));

        return portaNoHost is { } porta
            ? construtor.WithPortBinding(porta, RabbitMqBuilder.RabbitMqPort).Build()
            : construtor.Build();
    }

    public static OpcoesDoRabbitMq BrokerDe(RabbitMqContainer broker) => new()
    {
        Host = broker.Hostname,
        Port = broker.GetMappedPublicPort(RabbitMqBuilder.RabbitMqPort),
        Usuario = UsuarioDoBroker,
        Senha = SenhaDoBroker,
        EsperasDeRetry = EsperasDeRetry,
    };

    /// <summary>As chaves de configuração do broker, como a API e o worker as leem.</summary>
    public static Dictionary<string, string?> ConfiguracaoDo(OpcoesDoRabbitMq broker)
    {
        var configuracao = new Dictionary<string, string?>
        {
            [$"{OpcoesDoRabbitMq.Secao}:{nameof(OpcoesDoRabbitMq.Host)}"] = broker.Host,
            [$"{OpcoesDoRabbitMq.Secao}:{nameof(OpcoesDoRabbitMq.Port)}"] = broker.Port.ToString(CultureInfo.InvariantCulture),
            [$"{OpcoesDoRabbitMq.Secao}:{nameof(OpcoesDoRabbitMq.Usuario)}"] = broker.Usuario,
            [$"{OpcoesDoRabbitMq.Secao}:{nameof(OpcoesDoRabbitMq.Senha)}"] = broker.Senha,
        };

        for (var tentativa = 0; tentativa < broker.EsperasDeRetry.Count; tentativa++)
        {
            configuracao[$"{OpcoesDoRabbitMq.Secao}:{nameof(OpcoesDoRabbitMq.EsperasDeRetry)}:{tentativa}"] =
                broker.EsperasDeRetry[tentativa].ToString("c", CultureInfo.InvariantCulture);
        }

        return configuracao;
    }

    public SessaoDeBanco AbrirSessao(ContaId? conta, string? connectionString = null, TimeProvider? relogio = null)
    {
        var servicos = new ServiceCollection();
        servicos.AddSingleton<IContaAtual>(new ContaAtualDeTeste(conta));

        if (relogio is not null)
        {
            servicos.AddSingleton(relogio);
        }

        servicos.AddPersistencia(connectionString ?? ConexaoDaAplicacao);

        return new SessaoDeBanco(servicos.BuildServiceProvider(validateScopes: true));
    }

    /// <summary>Conexão crua, sem EF Core, sem filtro e sem interceptor.</summary>
    public async Task<NpgsqlConnection> AbrirConexaoAsync(string connectionString, ContaId? conta = null)
    {
        var conexao = new NpgsqlConnection(connectionString);
        await conexao.OpenAsync();

        if (conta is not null)
        {
            await conexao.ExecutarAsync("select set_config('app.conta_id', @conta, false)", ("conta", conta.Value.ToString()));
        }

        return conexao;
    }

    /// <summary>
    /// Espera, por condição, até alguém estar parado na fila de uma trava por chave. É o que prova que
    /// uma requisição está esperando, sem depender de quanto tempo ela leva para chegar lá.
    /// </summary>
    public async Task EsperarAlguemNaFilaDaTravaAsync(string chave)
    {
        await using var conexao = await AbrirConexaoAsync(ConexaoDoSuperusuario);
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        // A trava consultiva de 64 bits aparece em pg_locks partida em duas metades de 32.
        const string NaFila = """
            select count(*)::int
            from pg_locks, (select hashtextextended(@chave, 0) as numero) alvo
            where locktype = 'advisory' and not granted
              and classid::bigint = (alvo.numero >> 32) & 4294967295
              and objid::bigint = alvo.numero & 4294967295
            """;

        while (await conexao.UmAsync<int>(NaFila, ("chave", chave)) == 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), limite.Token);
        }
    }

    private string ConexaoDe(string usuario, string senha) =>
        new NpgsqlConnectionStringBuilder(_postgres.GetConnectionString())
        {
            Username = usuario,
            Password = senha,
        }.ConnectionString;
}
