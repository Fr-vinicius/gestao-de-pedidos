using Pedidos.Application.Comum;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo.ObterProduto;

public sealed class ObterProdutoHandler(IContaAtual contaAtual, IConsultaDeProdutos consulta)
{
    public async Task<Resultado<ProdutoCadastrado>> ExecutarAsync(ProdutoId id, CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return ErrosDeSessao.Invalida;
        }

        // Produto de outra conta não aparece na consulta: a resposta é a mesma de um id que não existe.
        var produto = await consulta.ObterAsync(id, cancellationToken);

        return produto is null ? ErrosDeProduto.NaoEncontrado : Resultado.Ok(produto);
    }
}
