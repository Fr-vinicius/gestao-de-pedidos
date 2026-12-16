using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Persistencia;

/// <summary>O que o banco recusa mesmo que a aplicação erre: as invariantes do domínio repetidas em constraints.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class TravasDoBancoTests(BancoFixture banco)
{
    [Fact]
    public async Task Historico_nao_aceita_o_mesmo_status_duas_vezes_no_mesmo_pedido()
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);

        var erro = await Should.ThrowAsync<PostgresException>(() => conexao.ExecutarAsync(
            """
            insert into pedidos.historico_status_pedido (id, conta_id, pedido_id, status_anterior, status_novo, ocorrido_em)
            values (@id, @conta, @pedido, null, 'Pendente', now())
            """,
            ("id", Guid.CreateVersion7()),
            ("conta", venda.Conta.Valor),
            ("pedido", venda.Pedido.Id.Valor)));

        erro.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
        erro.ConstraintName.ShouldBe("ix_historico_status_pedido_pedido_id_status_novo");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public async Task Pedido_nao_aceita_valor_zero_nem_negativo(string valor)
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);

        var erro = await Should.ThrowAsync<PostgresException>(() => conexao.ExecutarAsync(
            $"update pedidos.pedidos set valor = {valor} where id = @id",
            ("id", venda.Pedido.Id.Valor)));

        erro.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
        erro.ConstraintName.ShouldBe("ck_pedidos_valor_positivo");
    }

    [Theory]
    [InlineData("Cancelado")]
    [InlineData("pendente")]
    [InlineData("")]
    public async Task Pedido_so_aceita_os_tres_status_do_enunciado(string status)
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);

        var erro = await Should.ThrowAsync<PostgresException>(() => conexao.ExecutarAsync(
            "update pedidos.pedidos set status = @status where id = @id",
            ("status", status),
            ("id", venda.Pedido.Id.Valor)));

        erro.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
        erro.ConstraintName.ShouldBe("ck_pedidos_status");
    }

    [Fact]
    public async Task Pedido_nao_aponta_para_cliente_de_outra_conta()
    {
        var conta = Dados.NovaConta();
        var vendaDeOutraConta = await banco.GravarVendaAsync(Dados.NovaConta());
        var produto = Dados.Produto(conta);
        var pedido = Dados.Pedido(conta, vendaDeOutraConta.Cliente, produto);

        await using var sessao = banco.AbrirSessao(conta);
        sessao.Contexto.AddRange(produto, pedido);
        var erro = await Should.ThrowAsync<PostgresException>(() => sessao.Contexto.SaveChangesAsync());

        erro.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
        erro.ConstraintName.ShouldBe("fk_pedidos_clientes_conta_id_cliente_id");
    }

    [Fact]
    public async Task Pedido_nao_aponta_para_produto_de_outra_conta()
    {
        var conta = Dados.NovaConta();
        var vendaDeOutraConta = await banco.GravarVendaAsync(Dados.NovaConta());
        var cliente = Dados.Cliente(conta);
        var pedido = Dados.Pedido(conta, cliente, vendaDeOutraConta.Produto);

        await using var sessao = banco.AbrirSessao(conta);
        sessao.Contexto.AddRange(cliente, pedido);
        var erro = await Should.ThrowAsync<PostgresException>(() => sessao.Contexto.SaveChangesAsync());

        erro.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
        erro.ConstraintName.ShouldBe("fk_pedidos_produtos_conta_id_produto_id");
    }

    [Fact]
    public async Task Historico_nao_leva_conta_diferente_da_do_pedido()
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);

        var erro = await Should.ThrowAsync<PostgresException>(() => conexao.ExecutarAsync(
            """
            insert into pedidos.historico_status_pedido (id, conta_id, pedido_id, status_anterior, status_novo, ocorrido_em)
            values (@id, @outraConta, @pedido, 'Pendente', 'Processando', now())
            """,
            ("id", Guid.CreateVersion7()),
            ("outraConta", Dados.NovaConta().Valor),
            ("pedido", venda.Pedido.Id.Valor)));

        erro.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
        erro.ConstraintName.ShouldBe("fk_historico_status_pedido_pedidos_conta_id_pedido_id");
    }

    [Fact]
    public async Task Cliente_com_pedido_nao_e_excluido()
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());

        await using var sessao = banco.AbrirSessao(venda.Conta);
        var cliente = await sessao.Contexto.Clientes.SingleAsync(c => c.Id == venda.Cliente.Id);
        sessao.Contexto.Remove(cliente);
        var erro = await Should.ThrowAsync<DbUpdateException>(() => sessao.Contexto.SaveChangesAsync());

        var erroDoBanco = erro.InnerException.ShouldBeOfType<PostgresException>();
        erroDoBanco.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
        erroDoBanco.ConstraintName.ShouldBe("fk_pedidos_clientes_conta_id_cliente_id");
    }

    [Fact]
    public async Task Produto_com_pedido_nao_e_excluido()
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());

        await using var sessao = banco.AbrirSessao(venda.Conta);
        var produto = await sessao.Contexto.Produtos.SingleAsync(p => p.Id == venda.Produto.Id);
        sessao.Contexto.Remove(produto);
        var erro = await Should.ThrowAsync<DbUpdateException>(() => sessao.Contexto.SaveChangesAsync());

        var erroDoBanco = erro.InnerException.ShouldBeOfType<PostgresException>();
        erroDoBanco.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
        erroDoBanco.ConstraintName.ShouldBe("fk_pedidos_produtos_conta_id_produto_id");
    }

    [Fact]
    public async Task Cliente_e_produto_sem_pedido_sao_excluidos()
    {
        var conta = Dados.NovaConta();
        var cliente = Dados.Cliente(conta);
        var produto = Dados.Produto(conta);

        await using (var sessao = banco.AbrirSessao(conta))
        {
            sessao.Contexto.AddRange(cliente, produto);
            await sessao.Contexto.SaveChangesAsync();
            sessao.Contexto.RemoveRange(cliente, produto);
            await sessao.Contexto.SaveChangesAsync();
        }

        await using var outraSessao = banco.AbrirSessao(conta);
        (await outraSessao.Contexto.Clientes.AnyAsync()).ShouldBeFalse();
        (await outraSessao.Contexto.Produtos.AnyAsync()).ShouldBeFalse();
    }
}
