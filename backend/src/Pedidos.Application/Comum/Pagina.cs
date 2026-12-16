namespace Pedidos.Application.Comum;

/// <summary>Uma página de uma lista, com o total de itens que a consulta encontrou em todas as páginas.</summary>
public sealed record Pagina<T>(IReadOnlyList<T> Itens, int Total, Paginacao Paginacao);
