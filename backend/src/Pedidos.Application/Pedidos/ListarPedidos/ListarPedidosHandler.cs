using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Pedidos.ListarPedidos;

public sealed class ListarPedidosHandler(IContaAtual contaAtual, IConsultaDePedidos consulta)
{
    public async Task<Resultado<Pagina<PedidoRegistrado>>> ExecutarAsync(
        ListarPedidosFiltro filtro,
        CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return ErrosDeSessao.Invalida;
        }

        var filtroConferido = FiltroDePedidos.Criar(filtro.Status, filtro.Busca, filtro.Ordem);
        if (filtroConferido.Falhou)
        {
            return filtroConferido.Erro;
        }

        var paginacao = Paginacao.Criar(filtro.Pagina, filtro.Tamanho);
        if (paginacao.Falhou)
        {
            return paginacao.Erro;
        }

        var pagina = await consulta.ListarAsync(filtroConferido.Valor, paginacao.Valor, cancellationToken);

        return Resultado.Ok(pagina);
    }
}
