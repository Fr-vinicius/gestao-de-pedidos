namespace Pedidos.Application.Pedidos.ListarPedidos;

/// <summary>O que a lista aceita, como chegou: os filtros, a ordem e a paginação, todos opcionais.</summary>
public sealed record ListarPedidosFiltro(string? Status, string? Busca, string? Ordem, int? Pagina, int? Tamanho);
