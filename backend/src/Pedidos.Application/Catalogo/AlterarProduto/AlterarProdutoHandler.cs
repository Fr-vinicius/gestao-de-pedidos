using Pedidos.Application.Comum;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo.AlterarProduto;

/// <summary>Troca o nome e o preço de um produto. Os pedidos já feitos guardam o nome e o preço do dia da venda e não mudam.</summary>
public sealed class AlterarProdutoHandler(
    IContaAtual contaAtual,
    IProdutoRepository produtos,
    IUnidadeDeTrabalho unidadeDeTrabalho)
{
    public async Task<Resultado<ProdutoCadastrado>> ExecutarAsync(
        AlterarProdutoComando comando,
        CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return ErrosDeSessao.Invalida;
        }

        var dados = DadosDoProduto.Criar(comando.Nome, comando.Preco);
        if (dados.Falhou)
        {
            return dados.Erro;
        }

        // Na mesma fila da exclusão: quem chega depois de o produto ser excluído já não o encontra,
        // em vez de gravar em cima de uma linha que deixou de existir.
        await produtos.TravarAsync(comando.Id, cancellationToken);

        var produto = await produtos.ObterPorIdAsync(comando.Id, cancellationToken);
        if (produto is null)
        {
            return ErrosDeProduto.NaoEncontrado;
        }

        produto.Alterar(dados.Valor.Nome, dados.Valor.Preco);
        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        return Resultado.Ok(ProdutoCadastrado.De(produto));
    }
}
