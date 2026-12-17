using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo.ListarProdutos;

public static class ErrosDeFiltroDeProdutos
{
    public static readonly ErroDeDominio OrdemInvalida = ErroDeDominio.Validacao(
        "produto.ordem_invalida",
        "Ordem inválida. Use campo:direcao, com nome, preco ou criado_em e asc ou desc.");
}
