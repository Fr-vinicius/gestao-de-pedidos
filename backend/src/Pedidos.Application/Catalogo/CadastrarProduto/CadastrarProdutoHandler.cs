using Pedidos.Application.Comum;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo.CadastrarProduto;

/// <summary>Cadastra um produto na conta da sessão. O nome não é único: a conta pode ter homônimos.</summary>
public sealed class CadastrarProdutoHandler(
    IContaAtual contaAtual,
    IProdutoRepository produtos,
    IGeradorDeId ids,
    IUnidadeDeTrabalho unidadeDeTrabalho,
    TimeProvider relogio)
{
    public async Task<Resultado<ProdutoCadastrado>> ExecutarAsync(
        CadastrarProdutoComando comando,
        CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is not { } conta)
        {
            return ErrosDeSessao.Invalida;
        }

        var dados = DadosDoProduto.Criar(comando.Nome, comando.Preco);
        if (dados.Falhou)
        {
            return dados.Erro;
        }

        var produto = Produto.Cadastrar(
            new ProdutoId(ids.Novo()),
            conta,
            dados.Valor.Nome,
            dados.Valor.Preco,
            relogio.GetUtcNow());

        produtos.Adicionar(produto);
        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        return Resultado.Ok(ProdutoCadastrado.De(produto));
    }
}
