using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pedidos.Domain.Comum;
using Pedidos.Infrastructure.Persistencia.Plataforma;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Persistencia;

/// <summary>
/// A camada do banco, sozinha: SQL direto com o usuário da aplicação, sem EF Core, sem filtro global e
/// sem interceptor.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class RowLevelSecurityTests(BancoFixture banco)
{
    public static TheoryData<string> TabelasPorConta => new()
    {
        "clientes.clientes",
        "catalogo.produtos",
        "pedidos.pedidos",
        "pedidos.historico_status_pedido",
        "plataforma.chaves_idempotencia",
    };

    [Theory]
    [MemberData(nameof(TabelasPorConta))]
    public async Task Sql_direto_sem_filtro_so_devolve_linhas_da_conta_da_sessao(string tabela)
    {
        var contaA = await GravarContaComDadosAsync();
        var contaB = await GravarContaComDadosAsync();

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, contaA);
        var contas = await conexao.ListarAsync<Guid>($"select distinct conta_id from {tabela}");

        contas.ShouldBe([contaA.Valor]);
        contas.ShouldNotContain(contaB.Valor);
    }

    [Theory]
    [MemberData(nameof(TabelasPorConta))]
    public async Task Sem_conta_na_sessao_nenhuma_linha_aparece(string tabela)
    {
        await GravarContaComDadosAsync();

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao);
        var linhas = await conexao.UmAsync<long>($"select count(*) from {tabela}");

        linhas.ShouldBe(0);
    }

    [Fact]
    public async Task Inserir_linha_para_outra_conta_e_recusado_pelo_banco()
    {
        var contaA = Dados.NovaConta();
        var contaB = Dados.NovaConta();
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, contaA);

        var erro = await Should.ThrowAsync<PostgresException>(() => conexao.ExecutarAsync(
            "insert into clientes.clientes (id, conta_id, nome, criado_em) values (@id, @conta, 'Intruso', now())",
            ("id", Guid.CreateVersion7()),
            ("conta", contaB.Valor)));

        erro.SqlState.ShouldBe(PostgresErrorCodes.InsufficientPrivilege);
        erro.MessageText.ShouldContain("row-level security");
    }

    [Fact]
    public async Task Inserir_linha_sem_conta_na_sessao_e_recusado_pelo_banco()
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao);

        var erro = await Should.ThrowAsync<PostgresException>(() => conexao.ExecutarAsync(
            "insert into clientes.clientes (id, conta_id, nome, criado_em) values (@id, @conta, 'Intruso', now())",
            ("id", Guid.CreateVersion7()),
            ("conta", Dados.NovaConta().Valor)));

        erro.SqlState.ShouldBe(PostgresErrorCodes.InsufficientPrivilege);
    }

    [Fact]
    public async Task Alterar_ou_excluir_linha_de_outra_conta_nao_alcanca_nada()
    {
        var vendaDaContaB = await banco.GravarVendaAsync(Dados.NovaConta());
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, Dados.NovaConta());

        var alteradas = await conexao.ExecutarAsync(
            "update catalogo.produtos set nome = 'Alterado por outra conta' where id = @id",
            ("id", vendaDaContaB.Produto.Id.Valor));
        var excluidas = await conexao.ExecutarAsync(
            "delete from catalogo.produtos where id = @id",
            ("id", vendaDaContaB.Produto.Id.Valor));

        alteradas.ShouldBe(0);
        excluidas.ShouldBe(0);
    }

    [Fact]
    public async Task Duas_contas_na_mesma_conexao_do_pool_nao_se_enxergam()
    {
        var contaA = await GravarContaComDadosAsync();
        var contaB = await GravarContaComDadosAsync();
        // Um pool de uma conexão só: as três sessões abaixo usam, uma depois da outra, a mesma conexão física.
        var umaConexaoSo = new NpgsqlConnectionStringBuilder(banco.ConexaoDaAplicacao) { MaxPoolSize = 1 }.ConnectionString;

        var (processoA, contasVistasPorA) = await ContasVisiveisAsync(contaA, umaConexaoSo);
        var (processoB, contasVistasPorB) = await ContasVisiveisAsync(contaB, umaConexaoSo);
        var (processoSemConta, contasVistasSemConta) = await ContasVisiveisAsync(conta: null, umaConexaoSo);

        processoB.ShouldBe(processoA);
        processoSemConta.ShouldBe(processoA);
        contasVistasPorA.ShouldBe([contaA]);
        contasVistasPorB.ShouldBe([contaB]);
        contasVistasSemConta.ShouldBeEmpty();
    }

    // Sem o filtro global, para sobrar só o que o banco deixa passar.
    private async Task<(int Processo, List<ContaId> Contas)> ContasVisiveisAsync(ContaId? conta, string connectionString)
    {
        await using var sessao = banco.AbrirSessao(conta, connectionString);

        var contas = await sessao.Contexto.Pedidos
            .IgnoreQueryFilters()
            .Select(pedido => pedido.ContaId)
            .Distinct()
            .ToListAsync();
        var processo = await sessao.Contexto.Database
            .SqlQuery<int>($"select pg_backend_pid() as \"Value\"")
            .SingleAsync();

        return (processo, contas);
    }

    private async Task<ContaId> GravarContaComDadosAsync()
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());

        await using var sessao = banco.AbrirSessao(venda.Conta);
        sessao.Contexto.Add(new ChaveDeIdempotencia(
            venda.Conta,
            Guid.CreateVersion7(),
            "POST /orders",
            new string('a', 64),
            Dados.Agora,
            Dados.Agora.AddHours(24)));
        await sessao.Contexto.SaveChangesAsync();

        return venda.Conta;
    }
}
