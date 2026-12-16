using Pedidos.Application.Comum;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo.ExcluirProduto;

/// <summary>Exclui um produto que não tem pedido. Produto com pedido fica: o pedido aponta para ele.</summary>
public sealed class ExcluirProdutoHandler(
    IContaAtual contaAtual,
    IProdutoRepository produtos,
    IUnidadeDeTrabalho unidadeDeTrabalho)
{
    public async Task<Resultado> ExecutarAsync(ProdutoId id, CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return Resultado.Falha(ErrosDeSessao.Invalida);
        }

        // A conferência e a exclusão rodam sob a trava do produto. Quem cria um pedido com ele pede a
        // mesma trava: ou o pedido chega antes e a exclusão é recusada aqui, ou chega depois e já não
        // encontra o produto. Nenhum dos dois esbarra na chave estrangeira do banco.
        await produtos.TravarAsync(id, cancellationToken);

        var produto = await produtos.ObterPorIdAsync(id, cancellationToken);
        if (produto is null)
        {
            return Resultado.Falha(ErrosDeProduto.NaoEncontrado);
        }

        if (await produtos.TemPedidosAsync(id, cancellationToken))
        {
            return Resultado.Falha(ErrosDeProduto.ComPedidos);
        }

        produtos.Remover(produto);
        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        return Resultado.Ok();
    }
}
