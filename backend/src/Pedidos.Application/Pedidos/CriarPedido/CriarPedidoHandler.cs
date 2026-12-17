using Pedidos.Application.Catalogo;
using Pedidos.Application.Clientes;
using Pedidos.Application.Comum;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Pedidos.CriarPedido;

/// <summary>
/// Cria o pedido Pendente. É aqui que fica a regra que cruza os agregados: o pedido aponta para um
/// cliente e um produto da própria conta, escolhidos pelo id ou cadastrados pelo nome, e guarda o nome
/// dos dois e o preço do produto como estavam na hora da venda. A mensagem OrderCreated nasce na mesma
/// gravação.
/// </summary>
public sealed class CriarPedidoHandler(
    IContaAtual contaAtual,
    IClienteRepository clientes,
    IProdutoRepository produtos,
    IPedidoRepository pedidos,
    IGeradorDeId ids,
    IUnidadeDeTrabalho unidadeDeTrabalho,
    MetricasDePedidos metricas,
    TimeProvider relogio)
{
    public async Task<Resultado<PedidoRegistrado>> ExecutarAsync(
        CriarPedidoComando comando,
        CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is not { } conta)
        {
            return ErrosDeSessao.Invalida;
        }

        var conferido = DadosDoPedido.Criar(comando);
        if (conferido.Falhou)
        {
            return conferido.Erro;
        }

        var dados = conferido.Valor;
        var agora = relogio.GetUtcNow();

        // As travas são pedidas sempre na mesma ordem, cliente antes de produto: dois pedidos
        // simultâneos esperam um pelo outro, e nunca um trava o que o outro precisa para terminar.
        var cliente = await EscolherClienteAsync(conta, dados, agora, cancellationToken);
        if (cliente.Falhou)
        {
            return cliente.Erro;
        }

        var produto = await EscolherProdutoAsync(conta, dados, agora, cancellationToken);
        if (produto.Falhou)
        {
            return produto.Erro;
        }

        if (cliente.Valor.Novo)
        {
            clientes.Adicionar(cliente.Valor.Cadastro);
        }

        if (produto.Valor.Novo)
        {
            produtos.Adicionar(produto.Valor.Cadastro);
        }

        var pedido = Pedido.Criar(
            new PedidoId(ids.Novo()),
            conta,
            new ClienteDoPedido(cliente.Valor.Cadastro.Id, cliente.Valor.Cadastro.Nome),
            new ProdutoDoPedido(produto.Valor.Cadastro.Id, produto.Valor.Cadastro.Nome, produto.Valor.Cadastro.Preco),
            dados.Valor,
            agora);

        pedidos.Adicionar(pedido);
        unidadeDeTrabalho.DepoisDeConfirmar(metricas.PedidoCriado);
        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        return Resultado.Ok(PedidoRegistrado.De(pedido));
    }

    private async Task<Resultado<CadastroEscolhido<Cliente>>> EscolherClienteAsync(
        ContaId conta,
        DadosDoPedido dados,
        DateTimeOffset agora,
        CancellationToken cancellationToken)
    {
        if (dados.ClienteId is { } id)
        {
            return await UsarClienteAsync(id, cancellationToken) is { } doId
                ? Resultado.Ok(new CadastroEscolhido<Cliente>(doId, Novo: false))
                : ErrosDeCliente.NaoEncontrado;
        }

        if (dados.Cliente is not { } nome)
        {
            return ErrosDeCriarPedido.ClienteNaoInformado;
        }

        // Quem informa o nome em vez de escolher um cadastro está cadastrando um cliente novo, mesmo que a
        // conta já tenha outro com o mesmo nome: nome não identifica cadastro, só o id identifica.
        var novo = Cliente.Cadastrar(new ClienteId(ids.Novo()), conta, nome, email: null, agora);

        return Resultado.Ok(new CadastroEscolhido<Cliente>(novo, Novo: true));
    }

    private async Task<Resultado<CadastroEscolhido<Produto>>> EscolherProdutoAsync(
        ContaId conta,
        DadosDoPedido dados,
        DateTimeOffset agora,
        CancellationToken cancellationToken)
    {
        if (dados.ProdutoId is { } id)
        {
            return await UsarProdutoAsync(id, cancellationToken) is { } doId
                ? Resultado.Ok(new CadastroEscolhido<Produto>(doId, Novo: false))
                : ErrosDeProduto.NaoEncontrado;
        }

        if (dados.Produto is not { } nome)
        {
            return ErrosDeCriarPedido.ProdutoNaoInformado;
        }

        // Como o cliente: o nome sem id é um produto novo. Ele nasce com o preço igual ao valor do pedido.
        var novo = Produto.Cadastrar(new ProdutoId(ids.Novo()), conta, nome, dados.Valor, agora);

        return Resultado.Ok(new CadastroEscolhido<Produto>(novo, Novo: true));
    }

    // Usar um cadastro é pedir a mesma trava da exclusão dele e só então ler: ou o pedido chega antes e
    // a exclusão é recusada, ou chega depois e já não encontra o cadastro. Ninguém esbarra na chave
    // estrangeira do banco.
    private async Task<Cliente?> UsarClienteAsync(ClienteId id, CancellationToken cancellationToken)
    {
        await clientes.TravarAsync(id, cancellationToken);
        return await clientes.ObterPorIdAsync(id, cancellationToken);
    }

    private async Task<Produto?> UsarProdutoAsync(ProdutoId id, CancellationToken cancellationToken)
    {
        await produtos.TravarAsync(id, cancellationToken);
        return await produtos.ObterPorIdAsync(id, cancellationToken);
    }
}
