using Pedidos.Api.Endpoints.Validacao;

namespace Pedidos.Api.Endpoints.Pedidos;

// Cliente e produto chegam em texto (cliente, produto) ou por id (cliente_id, produto_id), e cada um
// por exatamente uma das formas: no contrato, só o valor é obrigatório. O erro de forma aparece no
// campo de texto, que é o do enunciado.
public sealed record CriarPedidoRequest(
    [property: DinheiroValido] decimal? Valor,
    [property: NomeOpcionalValido, FormaDoClienteValida] string? Cliente = null,
    Guid? ClienteId = null,
    [property: NomeOpcionalValido, FormaDoProdutoValida] string? Produto = null,
    Guid? ProdutoId = null);
