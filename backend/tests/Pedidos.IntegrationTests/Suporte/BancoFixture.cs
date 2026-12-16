using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;
using Pedidos.Infrastructure.Persistencia;
using Testcontainers.PostgreSql;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// Postgres descartável, montado como o do compose: os três usuários saem do mesmo script de
/// inicialização, e as migrations são aplicadas do zero com o usuário dono.
/// </summary>
public sealed class BancoFixture : IAsyncLifetime
{
    // Senhas de um contêiner que nasce e morre com a execução dos testes.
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

    /// <summary>Ignora o RLS. Serve para preparar e conferir dados por fora da aplicação.</summary>
    public string ConexaoDoSuperusuario => _postgres.GetConnectionString();

    public string ConexaoDoDono => ConexaoDe("pedidos_owner", SenhaDoDono);

    public string ConexaoDaAplicacao => ConexaoDe("pedidos_app", SenhaDaAplicacao);

    public string ConexaoDoPublicador => ConexaoDe("pedidos_outbox", SenhaDoPublicador);

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        await using var contexto = PedidosDbContextFactory.Criar(ConexaoDoDono);
        await contexto.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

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
