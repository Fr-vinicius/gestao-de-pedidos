namespace Pedidos.Application.Catalogo.ListarProdutos;

/// <summary>O que a lista aceita, como chegou: os dois filtros por nome, a ordem e a paginação, todos opcionais.</summary>
public sealed record ListarProdutosFiltro(string? Busca, string? Nome, string? Ordem, int? Pagina, int? Tamanho);
