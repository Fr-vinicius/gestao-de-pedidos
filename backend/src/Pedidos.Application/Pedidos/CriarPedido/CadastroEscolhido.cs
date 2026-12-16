namespace Pedidos.Application.Pedidos.CriarPedido;

/// <summary>
/// O cliente ou o produto que o pedido vai usar. Novo é o que o pedido em texto cadastra: ele só entra
/// na gravação depois que o pedido inteiro foi aceito.
/// </summary>
internal sealed record CadastroEscolhido<T>(T Cadastro, bool Novo);
