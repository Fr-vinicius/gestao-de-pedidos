using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo.ListarProdutos;

public sealed class ListarProdutosHandler(IContaAtual contaAtual, IConsultaDeProdutos consulta)
{
    public async Task<Resultado<Pagina<ProdutoCadastrado>>> ExecutarAsync(
        ListarProdutosFiltro filtro,
        CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return ErrosDeSessao.Invalida;
        }

        var ordem = OrdemDeProdutos.Criar(filtro.Ordem);
        if (ordem.Falhou)
        {
            return ordem.Erro;
        }

        var paginacao = Paginacao.Criar(filtro.Pagina, filtro.Tamanho);
        if (paginacao.Falhou)
        {
            return paginacao.Erro;
        }

        var pagina = await consulta.ListarAsync(
            FiltroPorNome.De(filtro.Busca, filtro.Nome),
            ordem.Valor,
            paginacao.Valor,
            cancellationToken);

        return Resultado.Ok(pagina);
    }
}
