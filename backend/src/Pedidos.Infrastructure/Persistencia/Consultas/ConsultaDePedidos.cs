using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Comum;
using Pedidos.Application.Pedidos;
using Pedidos.Application.Pedidos.ListarPedidos;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Infrastructure.Persistencia.Consultas;

internal sealed class ConsultaDePedidos(PedidosDbContext contexto) : IConsultaDePedidos
{
    public Task<Pagina<PedidoRegistrado>> ListarAsync(
        FiltroDePedidos filtro,
        Paginacao paginacao,
        CancellationToken cancellationToken)
    {
        var pedidos = contexto.Pedidos.AsNoTracking();

        if (filtro.Status is { } status)
        {
            pedidos = pedidos.Where(pedido => pedido.Status == status);
        }

        // Os nomes são objetos de valor: a conversão para texto é o que deixa o banco comparar em minúsculas.
        if (filtro.Trecho is { } trecho)
        {
            pedidos = pedidos.Where(pedido =>
                ((string)(object)pedido.Cliente.Nome).ToLower().Contains(trecho)
                || ((string)(object)pedido.Produto.Nome).ToLower().Contains(trecho));
        }

        return Ordenar(pedidos, filtro.Ordem)
            .Select(pedido => new PedidoRegistrado(
                pedido.Id,
                pedido.Cliente.Id,
                pedido.Cliente.Nome,
                pedido.Produto.Id,
                pedido.Produto.Nome,
                pedido.Valor,
                pedido.Status,
                pedido.DataCriacao))
            .PaginarAsync(paginacao, cancellationToken);
    }

    public async Task<PedidoComHistorico?> ObterAsync(PedidoId id, CancellationToken cancellationToken)
    {
        // O histórico é parte do agregado e volta do banco sem ordem: quem o ordena é o próprio pedido.
        var pedido = await contexto.Pedidos.AsNoTracking()
            .FirstOrDefaultAsync(pedido => pedido.Id == id, cancellationToken);

        return pedido is null ? null : PedidoComHistorico.De(pedido);
    }

    public async Task<ContagemPorStatus> ContarPorStatusAsync(CancellationToken cancellationToken)
    {
        var quantidades = await contexto.Pedidos.AsNoTracking()
            .GroupBy(pedido => pedido.Status)
            .Select(grupo => new { Status = grupo.Key, Quantidade = grupo.Count() })
            .ToDictionaryAsync(linha => linha.Status, linha => linha.Quantidade, cancellationToken);

        // Status sem pedido não aparece no agrupamento, e conta zero.
        return new ContagemPorStatus(
            quantidades.GetValueOrDefault(StatusDoPedido.Pendente),
            quantidades.GetValueOrDefault(StatusDoPedido.Processando),
            quantidades.GetValueOrDefault(StatusDoPedido.Finalizado));
    }

    // O id desempata na mesma direção. Ele é um UUID v7, que segue a ordem de criação: sem o desempate,
    // dois pedidos com o mesmo valor poderiam trocar de página entre uma consulta e outra.
    private static IQueryable<Pedido> Ordenar(IQueryable<Pedido> pedidos, OrdemDePedidos ordem)
    {
        var ordenados = ordem.Campo switch
        {
            CampoDeOrdem.Valor => Por(pedidos, pedido => pedido.Valor, ordem.Decrescente),
            CampoDeOrdem.Cliente => Por(pedidos, pedido => ((string)(object)pedido.Cliente.Nome).ToLower(), ordem.Decrescente),
            CampoDeOrdem.Produto => Por(pedidos, pedido => ((string)(object)pedido.Produto.Nome).ToLower(), ordem.Decrescente),
            _ => Por(pedidos, pedido => pedido.DataCriacao, ordem.Decrescente),
        };

        return ordem.Decrescente ? ordenados.ThenByDescending(pedido => pedido.Id) : ordenados.ThenBy(pedido => pedido.Id);
    }

    private static IOrderedQueryable<Pedido> Por<TChave>(
        IQueryable<Pedido> pedidos,
        Expression<Func<Pedido, TChave>> chave,
        bool decrescente) =>
        decrescente ? pedidos.OrderByDescending(chave) : pedidos.OrderBy(chave);
}
