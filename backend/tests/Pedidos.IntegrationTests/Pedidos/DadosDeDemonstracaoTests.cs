using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Pedidos.Domain.Comum;
using Pedidos.Infrastructure.Persistencia;
using Pedidos.IntegrationTests.Suporte;
using Pedidos.Migrator;
using Shouldly;

namespace Pedidos.IntegrationTests.Pedidos;

/// <summary>O seed do Migrator: clientes, produtos e pedidos Finalizado para as duas contas de demonstração.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class DadosDeDemonstracaoTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string Senha1 = "demonstracao-de-teste-1";
    private const string Senha2 = "demonstracao-de-teste-2";
    private const int PedidosPorConta = 12;

    private static readonly DateTimeOffset Agora = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private readonly string _email1 = ApiDeIdentidadeExtensions.NovoEmail();
    private readonly string _email2 = ApiDeIdentidadeExtensions.NovoEmail();

    private IConfiguration Configuracao(bool ligado = true) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Seed:Demo"] = ligado ? "true" : "false",
            ["Seed:Email1"] = _email1,
            ["Seed:Senha1"] = Senha1,
            ["Seed:Email2"] = _email2,
            ["Seed:Senha2"] = Senha2,
        })
        .Build();

    // Como o Migrator: as contas primeiro, com o usuário dono das tabelas, e depois os dados de cada uma.
    private async Task<Resultado<int>> SemearAsync(bool ligado = true)
    {
        var configuracao = Configuracao(ligado);
        var relogio = new FakeTimeProvider(Agora);

        await using (var contexto = PedidosDbContextFactory.Criar(banco.ConexaoDoDono))
        {
            (await ContasDeDemonstracao.CriarAsync(contexto, configuracao, relogio)).Sucesso.ShouldBeTrue();
        }

        return await DadosDeDemonstracao.CriarAsync(banco.ConexaoDoDono, configuracao, relogio);
    }

    [Fact]
    public async Task Seed_cria_clientes_produtos_e_pedidos_finalizados_com_o_historico_completo_para_as_duas_contas()
    {
        var resultado = await SemearAsync();

        resultado.Valor.ShouldBe(2 * PedidosPorConta);

        using var cliente = fabrica.CreateClient();
        foreach (var (email, senha) in new[] { (_email1, Senha1), (_email2, Senha2) })
        {
            var sessao = await EntrarAsync(cliente, email, senha);

            using var pedidos = await cliente.ObterAsync(ApiDePedidosExtensions.Pedidos, sessao.AccessToken);
            using var clientes = await cliente.ObterAsync(ApiDeCadastrosExtensions.Clientes, sessao.AccessToken);
            using var produtos = await cliente.ObterAsync(ApiDeCadastrosExtensions.Produtos, sessao.AccessToken);
            using var resumo = await cliente.ObterAsync(ApiDePedidosExtensions.Resumo, sessao.AccessToken);

            pedidos.Header("X-Total-Count").ShouldBe($"{PedidosPorConta}");
            (await clientes.LerJsonAsync()).GetArrayLength().ShouldBe(4);
            (await produtos.LerJsonAsync()).GetArrayLength().ShouldBe(4);
            (await resumo.Content.ReadAsStringAsync()).ShouldBe($$"""{"pendente":0,"processando":0,"finalizado":{{PedidosPorConta}}}""");

            // Datas espalhadas pelos últimos dias, contadas do relógio, e nenhuma no futuro.
            var lista = await pedidos.LerJsonAsync();
            var datas = lista.EnumerateArray().Select(pedido => pedido.GetProperty("data_criacao").GetDateTimeOffset()).ToList();
            datas.ShouldAllBe(data => data < Agora && data > Agora.AddDays(-8));
            datas.Distinct().Count().ShouldBe(PedidosPorConta);

            using var detalhe = await cliente.ObterAsync($"/orders/{lista[0].Id()}", sessao.AccessToken);
            (await detalhe.LerJsonAsync()).GetProperty("historico").EnumerateArray()
                .Select(linha => $"{linha.GetProperty("status_anterior").GetString()}>{linha.GetProperty("status_novo").GetString()}")
                .ShouldBe([">Pendente", "Pendente>Processando", "Processando>Finalizado"]);
        }
    }

    [Fact]
    public async Task Pedidos_de_demonstracao_nao_deixam_mensagem_no_outbox_e_cada_um_tem_as_tres_linhas_do_historico()
    {
        await SemearAsync();

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var contas = await ContasAsync(conexao);
        foreach (var conta in contas)
        {
            var contagem = await conexao.UmAsync<string>(
                """
                select (select count(*) from pedidos.pedidos where conta_id = @conta and status = 'Finalizado')
                    || '|' || (select count(*) from pedidos.historico_status_pedido where conta_id = @conta)
                    || '|' || (select count(*) from plataforma.outbox_mensagens where conta_id = @conta)
                """,
                ("conta", conta));
            contagem.ShouldBe($"{PedidosPorConta}|{3 * PedidosPorConta}|0");
        }
    }

    [Fact]
    public async Task As_duas_contas_tem_dados_diferentes()
    {
        await SemearAsync();

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var contas = await ContasAsync(conexao);
        var clientes = new List<List<string>>();
        foreach (var conta in contas)
        {
            clientes.Add(await conexao.ListarAsync<string>(
                "select nome from clientes.clientes where conta_id = @conta order by nome",
                ("conta", conta)));
        }

        clientes[0].ShouldNotBeEmpty();
        clientes[0].Intersect(clientes[1]).ShouldBeEmpty();
    }

    [Fact]
    public async Task Seed_repetido_nao_duplica_nem_altera_os_dados()
    {
        await SemearAsync();

        var repetido = await SemearAsync();

        repetido.Valor.ShouldBe(0);
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        foreach (var conta in await ContasAsync(conexao))
        {
            (await conexao.UmAsync<long>("select count(*) from pedidos.pedidos where conta_id = @conta", ("conta", conta)))
                .ShouldBe(PedidosPorConta);
            (await conexao.UmAsync<long>("select count(*) from clientes.clientes where conta_id = @conta", ("conta", conta)))
                .ShouldBe(4);
        }
    }

    [Fact]
    public async Task Seed_desligado_nao_cria_nada()
    {
        var resultado = await SemearAsync(ligado: false);

        resultado.Valor.ShouldBe(0);
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        (await ContasAsync(conexao)).ShouldBeEmpty();
    }

    // A conta 1 primeiro.
    private Task<List<Guid>> ContasAsync(NpgsqlConnection conexao) =>
        conexao.ListarAsync<Guid>(
            "select conta_id from identidade.usuarios where email in (@email1, @email2) order by email = @email1 desc",
            ("email1", _email1),
            ("email2", _email2));

    private static async Task<SessaoAberta> EntrarAsync(HttpClient cliente, string email, string senha)
    {
        using var resposta = await cliente.EntrarAsync(email, senha);
        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);

        return await resposta.LerSessaoAsync(email);
    }
}
