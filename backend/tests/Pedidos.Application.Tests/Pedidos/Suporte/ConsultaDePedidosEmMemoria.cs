using Pedidos.Application.Comum;
using Pedidos.Application.Pedidos;
using Pedidos.Application.Pedidos.ListarPedidos;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Tests.Pedidos.Suporte;

internal sealed class ConsultaDePedidosEmMemoria(PedidosEmMemoria pedidos) : IConsultaDePedidos
{
    public Task<Pagina<PedidoRegistrado>> ListarAsync(
        FiltroDePedidos filtro,
        Paginacao paginacao,
        CancellationToken cancellationToken)
    {
        var filtrados = pedidos.DaContaDaSessao
            .Where(pedido => filtro.Status is null || pedido.Status == filtro.Status)
            .Where(pedido => filtro.Trecho is null
                || pedido.Cliente.Nome.Valor.ToLowerInvariant().Contains(filtro.Trecho)
                || pedido.Produto.Nome.Valor.ToLowerInvariant().Contains(filtro.Trecho));

        var encontrados = Ordenar(filtrados, filtro.Ordem).Select(PedidoRegistrado.De).ToList();
        var itens = encontrados.Skip(paginacao.Pular).Take(paginacao.Tamanho).ToList();

        return Task.FromResult(new Pagina<PedidoRegistrado>(itens, encontrados.Count, paginacao));
    }

    public Task<PedidoComHistorico?> ObterAsync(PedidoId id, CancellationToken cancellationToken) =>
        Task.FromResult(pedidos.DaContaDaSessao.Where(pedido => pedido.Id == id).Select(PedidoComHistorico.De).SingleOrDefault());

    public Task<ContagemPorStatus> ContarPorStatusAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new ContagemPorStatus(
            Quantos(StatusDoPedido.Pendente),
            Quantos(StatusDoPedido.Processando),
            Quantos(StatusDoPedido.Finalizado)));

    private int Quantos(StatusDoPedido status) => pedidos.DaContaDaSessao.Count(pedido => pedido.Status == status);

    private static IEnumerable<Pedido> Ordenar(IEnumerable<Pedido> pedidos, OrdemDePedidos ordem)
    {
        Func<Pedido, IComparable> chave = ordem.Campo switch
        {
            CampoDeOrdem.Valor => pedido => pedido.Valor.Valor,
            CampoDeOrdem.Cliente => pedido => pedido.Cliente.Nome.Valor.ToLowerInvariant(),
            CampoDeOrdem.Produto => pedido => pedido.Produto.Nome.Valor.ToLowerInvariant(),
            _ => pedido => pedido.DataCriacao,
        };

        return ordem.Decrescente
            ? pedidos.OrderByDescending(chave).ThenByDescending(pedido => pedido.Id.Valor)
            : pedidos.OrderBy(chave).ThenBy(pedido => pedido.Id.Valor);
    }
}
