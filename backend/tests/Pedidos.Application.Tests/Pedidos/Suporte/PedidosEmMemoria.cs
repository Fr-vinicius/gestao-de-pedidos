using Pedidos.Application.Pedidos;
using Pedidos.Application.Tests.Suporte;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Tests.Pedidos.Suporte;

/// <summary>Guarda os pedidos de todas as contas e, como o banco, só mostra os da conta da sessão.</summary>
internal sealed class PedidosEmMemoria(SessaoFalsa sessao) : IPedidoRepository
{
    public List<Pedido> Itens { get; } = [];

    public IEnumerable<Pedido> DaContaDaSessao => Itens.Where(pedido => pedido.ContaId == sessao.ContaId);

    public void Adicionar(Pedido pedido) => Itens.Add(pedido);

    public Task<Pedido?> ObterPorIdAsync(PedidoId id, CancellationToken cancellationToken) =>
        Task.FromResult(DaContaDaSessao.SingleOrDefault(pedido => pedido.Id == id));
}
