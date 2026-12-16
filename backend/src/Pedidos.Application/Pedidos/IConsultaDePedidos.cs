using Pedidos.Application.Comum;
using Pedidos.Application.Pedidos.ListarPedidos;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Pedidos;

/// <summary>Leitura direta, sem passar pelo agregado: a lista, o detalhe e a contagem só são exibidos.</summary>
public interface IConsultaDePedidos
{
    /// <summary>Os pedidos da conta, na ordem pedida e, em empate, por id na mesma direção.</summary>
    Task<Pagina<PedidoRegistrado>> ListarAsync(
        FiltroDePedidos filtro,
        Paginacao paginacao,
        CancellationToken cancellationToken);

    Task<PedidoComHistorico?> ObterAsync(PedidoId id, CancellationToken cancellationToken);

    Task<ContagemPorStatus> ContarPorStatusAsync(CancellationToken cancellationToken);
}
