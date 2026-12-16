using Microsoft.EntityFrameworkCore;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;
using Pedidos.Domain.Pedidos;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Persistencia;

[Collection(ColecaoDeBanco.Nome)]
public sealed class IdaEVoltaDosAgregadosTests(BancoFixture banco)
{
    private static readonly DateTimeOffset UmSegundoDepois = Dados.Agora.AddSeconds(1);
    private static readonly DateTimeOffset SeisSegundosDepois = Dados.Agora.AddSeconds(6);

    [Fact]
    public async Task Conta_volta_do_banco_como_foi_gravada()
    {
        var conta = Conta.Criar(Dados.NovaConta(), "Loja da Maria", Dados.Agora).Valor;

        await GravarSemContaAsync(conta);

        await using var sessao = banco.AbrirSessao(conta: null);
        var lida = await sessao.Contexto.Contas.SingleAsync(c => c.Id == conta.Id);
        lida.Nome.ShouldBe("Loja da Maria");
        lida.CriadaEm.ShouldBe(Dados.Agora);
    }

    [Fact]
    public async Task Usuario_volta_do_banco_com_email_hash_e_bloqueio()
    {
        var conta = Conta.Criar(Dados.NovaConta(), "Loja da Maria", Dados.Agora).Valor;
        var usuario = NovoUsuario(conta.Id);
        for (var tentativa = 0; tentativa < Usuario.MaximoDeTentativas; tentativa++)
        {
            usuario.RegistrarTentativaFalha(UmSegundoDepois);
        }

        await GravarSemContaAsync(conta, usuario);

        await using var sessao = banco.AbrirSessao(conta: null);
        var lido = await sessao.Contexto.Usuarios.SingleAsync(u => u.Email == usuario.Email);
        lido.Id.ShouldBe(usuario.Id);
        lido.ContaId.ShouldBe(conta.Id);
        lido.Nome.ShouldBe("Maria Souza");
        lido.SenhaHash.ShouldBe("hash-de-teste");
        lido.TentativasFalhas.ShouldBe(Usuario.MaximoDeTentativas);
        lido.BloqueadoAte.ShouldBe(UmSegundoDepois + Usuario.DuracaoDoBloqueio);
        lido.CriadoEm.ShouldBe(Dados.Agora);
    }

    [Fact]
    public async Task Refresh_token_volta_do_banco_com_uso_e_revogacao()
    {
        var conta = Conta.Criar(Dados.NovaConta(), "Loja da Maria", Dados.Agora).Valor;
        var usuario = NovoUsuario(conta.Id);
        var primeiro = RefreshToken.Emitir(
            Guid.CreateVersion7(), usuario.Id, Guid.CreateVersion7(), $"hash-{Guid.CreateVersion7()}", Dados.Agora);
        var sucessor = primeiro.Renovar(Guid.CreateVersion7(), $"hash-{Guid.CreateVersion7()}", UmSegundoDepois).Valor;
        sucessor.Revogar(SeisSegundosDepois);

        await GravarSemContaAsync(conta, usuario, primeiro, sucessor);

        await using var sessao = banco.AbrirSessao(conta: null);
        var familia = await sessao.Contexto.RefreshTokens
            .Where(token => token.FamiliaId == primeiro.FamiliaId)
            .OrderBy(token => token.CriadoEm)
            .ToListAsync();

        familia.Count.ShouldBe(2);
        familia[0].Id.ShouldBe(primeiro.Id);
        familia[0].UsuarioId.ShouldBe(usuario.Id);
        familia[0].TokenHash.ShouldBe(primeiro.TokenHash);
        familia[0].ExpiraEm.ShouldBe(Dados.Agora + RefreshToken.Validade);
        familia[0].UsadoEm.ShouldBe(UmSegundoDepois);
        familia[0].RevogadoEm.ShouldBeNull();
        familia[1].Id.ShouldBe(sucessor.Id);
        familia[1].CriadoEm.ShouldBe(UmSegundoDepois);
        familia[1].UsadoEm.ShouldBeNull();
        familia[1].RevogadoEm.ShouldBe(SeisSegundosDepois);
    }

    [Fact]
    public async Task Cliente_com_email_volta_do_banco_como_foi_gravado()
    {
        var conta = Dados.NovaConta();
        var cliente = Dados.Cliente(conta, "Maria Souza", "Maria@Exemplo.com");

        await GravarAsync(conta, cliente);

        await using var sessao = banco.AbrirSessao(conta);
        var lido = await sessao.Contexto.Clientes.SingleAsync(c => c.Id == cliente.Id);
        lido.ContaId.ShouldBe(conta);
        lido.Nome.ShouldBe(cliente.Nome);
        lido.Email.ShouldBe(Email.Criar("maria@exemplo.com").Valor);
        lido.CriadoEm.ShouldBe(Dados.Agora);
    }

    [Fact]
    public async Task Cliente_sem_email_volta_do_banco_sem_email()
    {
        var conta = Dados.NovaConta();
        var cliente = Dados.Cliente(conta);

        await GravarAsync(conta, cliente);

        await using var sessao = banco.AbrirSessao(conta);
        var lido = await sessao.Contexto.Clientes.SingleAsync(c => c.Id == cliente.Id);
        lido.Email.ShouldBeNull();
    }

    [Fact]
    public async Task Alteracao_do_cliente_e_gravada()
    {
        var conta = Dados.NovaConta();
        var cliente = Dados.Cliente(conta);
        await GravarAsync(conta, cliente);

        await using (var sessao = banco.AbrirSessao(conta))
        {
            var carregado = await sessao.Contexto.Clientes.SingleAsync(c => c.Id == cliente.Id);
            carregado.Alterar(NomeDoCliente.Criar("Maria de Souza").Valor, Email.Criar("maria@exemplo.com").Valor);
            await sessao.Contexto.SaveChangesAsync();
        }

        await using var outraSessao = banco.AbrirSessao(conta);
        var lido = await outraSessao.Contexto.Clientes.SingleAsync(c => c.Id == cliente.Id);
        lido.Nome.Valor.ShouldBe("Maria de Souza");
        lido.Email?.Endereco.ShouldBe("maria@exemplo.com");
    }

    [Fact]
    public async Task Produto_volta_do_banco_com_o_preco_em_duas_casas()
    {
        var conta = Dados.NovaConta();
        var produto = Dados.Produto(conta, "Curso de Excel", 249.90m);

        await GravarAsync(conta, produto);

        await using var sessao = banco.AbrirSessao(conta);
        var lido = await sessao.Contexto.Produtos.SingleAsync(p => p.Id == produto.Id);
        lido.ContaId.ShouldBe(conta);
        lido.Nome.ShouldBe(produto.Nome);
        lido.Preco.ShouldBe(Dinheiro.Criar(249.90m).Valor);
        lido.CriadoEm.ShouldBe(Dados.Agora);
    }

    [Fact]
    public async Task Pedido_volta_do_banco_com_o_retrato_da_venda_e_o_historico_na_ordem()
    {
        var conta = Dados.NovaConta();
        var cliente = Dados.Cliente(conta);
        var produto = Dados.Produto(conta, preco: 249.90m);
        var pedido = Dados.Pedido(conta, cliente, produto, valor: 199.90m);
        pedido.IniciarProcessamento(UmSegundoDepois);
        pedido.Finalizar(SeisSegundosDepois);

        await GravarAsync(conta, cliente, produto, pedido);

        await using var sessao = banco.AbrirSessao(conta);
        var lido = await PedidoAsync(sessao, pedido.Id);
        lido.ContaId.ShouldBe(conta);
        lido.Cliente.ShouldBe(new ClienteDoPedido(cliente.Id, cliente.Nome));
        lido.Produto.ShouldBe(new ProdutoDoPedido(produto.Id, produto.Nome, Dinheiro.Criar(249.90m).Valor));
        lido.Valor.ShouldBe(Dinheiro.Criar(199.90m).Valor);
        lido.Status.ShouldBe(StatusDoPedido.Finalizado);
        lido.DataCriacao.ShouldBe(Dados.Agora);
        lido.AtualizadoEm.ShouldBe(SeisSegundosDepois);
        lido.Eventos.ShouldBeEmpty();
        lido.Historico.ShouldBe(
        [
            new AlteracaoDeStatus(null, StatusDoPedido.Pendente, Dados.Agora),
            new AlteracaoDeStatus(StatusDoPedido.Pendente, StatusDoPedido.Processando, UmSegundoDepois),
            new AlteracaoDeStatus(StatusDoPedido.Processando, StatusDoPedido.Finalizado, SeisSegundosDepois),
        ]);
    }

    [Fact]
    public async Task Pedido_carregado_do_banco_segue_as_transicoes_e_grava_cada_uma()
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());

        await using (var sessao = banco.AbrirSessao(venda.Conta))
        {
            var pedido = await sessao.Contexto.Pedidos.SingleAsync(p => p.Id == venda.Pedido.Id);
            pedido.IniciarProcessamento(UmSegundoDepois).Valor.ShouldBe(Transicao.Aplicada);
            await sessao.Contexto.SaveChangesAsync();
        }

        await using (var sessao = banco.AbrirSessao(venda.Conta))
        {
            var pedido = await sessao.Contexto.Pedidos.SingleAsync(p => p.Id == venda.Pedido.Id);
            pedido.Finalizar(SeisSegundosDepois).Valor.ShouldBe(Transicao.Aplicada);
            await sessao.Contexto.SaveChangesAsync();
        }

        await using var leitura = banco.AbrirSessao(venda.Conta);
        var lido = await PedidoAsync(leitura, venda.Pedido.Id);
        lido.Status.ShouldBe(StatusDoPedido.Finalizado);
        lido.AtualizadoEm.ShouldBe(SeisSegundosDepois);
        lido.Historico.Select(linha => linha.StatusNovo).ShouldBe(
            [StatusDoPedido.Pendente, StatusDoPedido.Processando, StatusDoPedido.Finalizado]);
    }

    private static Usuario NovoUsuario(ContaId conta) =>
        Usuario.Criar(
            new UsuarioId(Guid.CreateVersion7()),
            conta,
            "Maria Souza",
            Email.Criar($"maria-{Guid.CreateVersion7()}@exemplo.com").Valor,
            "hash-de-teste",
            Dados.Agora).Valor;

    // Carrega sem pedir ordem: a sequência do histórico é garantida pelo próprio agregado.
    private static Task<Pedido> PedidoAsync(SessaoDeBanco sessao, PedidoId id) =>
        sessao.Contexto.Pedidos.SingleAsync(pedido => pedido.Id == id);

    private Task GravarSemContaAsync(params object[] entidades) => GravarAsync(conta: null, entidades);

    private async Task GravarAsync(ContaId? conta, params object[] entidades)
    {
        await using var sessao = banco.AbrirSessao(conta);
        sessao.Contexto.AddRange(entidades);
        await sessao.Contexto.SaveChangesAsync();
    }
}
