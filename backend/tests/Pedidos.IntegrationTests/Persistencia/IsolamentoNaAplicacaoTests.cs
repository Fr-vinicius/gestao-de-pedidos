using Microsoft.EntityFrameworkCore;
using Pedidos.Domain.Comum;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Persistencia;

/// <summary>
/// A camada da aplicação, sozinha: as sessões de leitura conectam com o superusuário, que ignora o
/// RLS. O que impede o vazamento aqui é só o filtro global e o interceptor.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class IsolamentoNaAplicacaoTests(BancoFixture banco)
{
    [Fact]
    public async Task Contexto_de_uma_conta_nao_lista_o_que_e_de_outra()
    {
        var vendaDaContaA = await banco.GravarVendaAsync(Dados.NovaConta());
        var vendaDaContaB = await banco.GravarVendaAsync(Dados.NovaConta());

        await using var sessao = banco.AbrirSessao(vendaDaContaB.Conta, banco.ConexaoDoSuperusuario);
        var clientes = await sessao.Contexto.Clientes.ToListAsync();
        var produtos = await sessao.Contexto.Produtos.ToListAsync();
        var pedidos = await sessao.Contexto.Pedidos.ToListAsync();

        clientes.ShouldHaveSingleItem().Id.ShouldBe(vendaDaContaB.Cliente.Id);
        produtos.ShouldHaveSingleItem().Id.ShouldBe(vendaDaContaB.Produto.Id);
        pedidos.ShouldHaveSingleItem().Id.ShouldBe(vendaDaContaB.Pedido.Id);
        pedidos.ShouldNotContain(pedido => pedido.Id == vendaDaContaA.Pedido.Id);
    }

    [Fact]
    public async Task Contexto_de_uma_conta_nao_encontra_por_id_o_que_e_de_outra()
    {
        var vendaDaContaA = await banco.GravarVendaAsync(Dados.NovaConta());

        await using var sessao = banco.AbrirSessao(Dados.NovaConta(), banco.ConexaoDoSuperusuario);
        var contexto = sessao.Contexto;

        (await contexto.Clientes.FindAsync(vendaDaContaA.Cliente.Id)).ShouldBeNull();
        (await contexto.Produtos.FindAsync(vendaDaContaA.Produto.Id)).ShouldBeNull();
        (await contexto.Pedidos.FindAsync(vendaDaContaA.Pedido.Id)).ShouldBeNull();
        (await contexto.Pedidos.FirstOrDefaultAsync(pedido => pedido.Id == vendaDaContaA.Pedido.Id)).ShouldBeNull();

        // O dado está lá e a conexão o alcança: sem o filtro, ele aparece.
        (await contexto.Pedidos.IgnoreQueryFilters().CountAsync(pedido => pedido.Id == vendaDaContaA.Pedido.Id))
            .ShouldBe(1);
    }

    [Fact]
    public async Task Contexto_sem_conta_nao_lista_nada()
    {
        await banco.GravarVendaAsync(Dados.NovaConta());

        await using var sessao = banco.AbrirSessao(conta: null, banco.ConexaoDoSuperusuario);

        (await sessao.Contexto.Clientes.AnyAsync()).ShouldBeFalse();
        (await sessao.Contexto.Produtos.AnyAsync()).ShouldBeFalse();
        (await sessao.Contexto.Pedidos.AnyAsync()).ShouldBeFalse();
    }

    [Fact]
    public async Task Gravar_entidade_de_outra_conta_e_recusado_antes_de_chegar_ao_banco()
    {
        var contaDaSessao = Dados.NovaConta();
        var clienteDeOutraConta = Dados.Cliente(Dados.NovaConta());

        await using var sessao = banco.AbrirSessao(contaDaSessao, banco.ConexaoDoSuperusuario);
        sessao.Contexto.Add(clienteDeOutraConta);

        var erro = await Should.ThrowAsync<InvalidOperationException>(() => sessao.Contexto.SaveChangesAsync());

        erro.Message.ShouldBe("Gravação recusada: Cliente não pertence à conta da sessão.");
        (await ExisteClienteAsync(clienteDeOutraConta.Id)).ShouldBeFalse();
    }

    [Fact]
    public async Task Gravar_sem_conta_na_sessao_e_recusado()
    {
        var cliente = Dados.Cliente(Dados.NovaConta());

        await using var sessao = banco.AbrirSessao(conta: null, banco.ConexaoDoSuperusuario);
        sessao.Contexto.Add(cliente);

        await Should.ThrowAsync<InvalidOperationException>(() => sessao.Contexto.SaveChangesAsync());
        (await ExisteClienteAsync(cliente.Id)).ShouldBeFalse();
    }

    [Fact]
    public async Task Alterar_ou_excluir_entidade_de_outra_conta_e_recusado()
    {
        var vendaDaContaA = await banco.GravarVendaAsync(Dados.NovaConta());

        // Só dá para carregar a entidade alheia desligando o filtro numa conexão que ignora o RLS.
        await using var sessao = banco.AbrirSessao(Dados.NovaConta(), banco.ConexaoDoSuperusuario);
        var produto = await sessao.Contexto.Produtos.IgnoreQueryFilters().SingleAsync(p => p.Id == vendaDaContaA.Produto.Id);

        produto.Alterar(NomeDoProduto.Criar("Alterado por outra conta").Valor, produto.Preco);
        await Should.ThrowAsync<InvalidOperationException>(() => sessao.Contexto.SaveChangesAsync());

        sessao.Contexto.Remove(produto);
        await Should.ThrowAsync<InvalidOperationException>(() => sessao.Contexto.SaveChangesAsync());

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var nome = await conexao.UmAsync<string>(
            "select nome from catalogo.produtos where id = @id",
            ("id", vendaDaContaA.Produto.Id.Valor));
        nome.ShouldBe(vendaDaContaA.Produto.Nome.Valor);
    }

    [Fact]
    public async Task Historico_e_gravado_com_a_conta_da_sessao()
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var contas = await conexao.ListarAsync<Guid>(
            "select conta_id from pedidos.historico_status_pedido where pedido_id = @pedido",
            ("pedido", venda.Pedido.Id.Valor));

        contas.ShouldBe([venda.Conta.Valor]);
    }

    private async Task<bool> ExisteClienteAsync(ClienteId id)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        return await conexao.UmAsync<bool>("select exists (select 1 from clientes.clientes where id = @id)", ("id", id.Valor));
    }
}
