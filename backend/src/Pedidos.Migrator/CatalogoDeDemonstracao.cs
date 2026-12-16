namespace Pedidos.Migrator;

/// <summary>
/// Os clientes e os produtos de cada conta de demonstração, e quem comprou o quê. As duas contas têm
/// dados diferentes, para o isolamento ficar visível ao entrar em uma e depois na outra.
/// </summary>
internal sealed record CatalogoDeDemonstracao(
    IReadOnlyList<(string Nome, string? Email)> Clientes,
    IReadOnlyList<(string Nome, decimal Preco)> Produtos)
{
    /// <summary>Cada pedido aponta para um cliente e um produto da lista da conta, pela posição. Do mais antigo ao mais novo.</summary>
    public static readonly IReadOnlyList<(int Cliente, int Produto)> Pedidos =
    [
        (0, 0), (1, 1), (2, 2), (3, 3), (0, 1), (1, 2),
        (2, 0), (3, 1), (0, 3), (1, 0), (2, 3), (3, 2),
    ];

    private static readonly CatalogoDeDemonstracao Primeira = new(
        [
            ("Maria Souza", "maria.souza@exemplo.com"),
            ("João Lima", "joao.lima@exemplo.com"),
            ("Ana Beatriz Rocha", null),
            ("Carlos Eduardo Dias", "carlos.dias@exemplo.com"),
        ],
        [
            ("Curso de Excel", 249.90m),
            ("Curso de Power BI", 399.00m),
            ("Mentoria em Finanças", 890.00m),
            ("E-book de Planilhas", 39.90m),
        ]);

    private static readonly CatalogoDeDemonstracao Segunda = new(
        [
            ("Padaria Bom Dia", "compras@padariabomdia.exemplo.com"),
            ("Mercado Central", "financeiro@mercadocentral.exemplo.com"),
            ("Restaurante Sabor da Serra", null),
            ("Cafeteria Grão Fino", "contato@graofino.exemplo.com"),
        ],
        [
            ("Café Torrado 1 kg", 58.50m),
            ("Farinha de Trigo 25 kg", 112.00m),
            ("Açúcar Cristal 50 kg", 189.90m),
            ("Embalagem Kraft (cento)", 74.30m),
        ]);

    public static CatalogoDeDemonstracao Da(int numeroDaConta) => numeroDaConta == 1 ? Primeira : Segunda;
}
