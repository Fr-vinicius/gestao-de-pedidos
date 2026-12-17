namespace Pedidos.Application.Analises;

/// <summary>
/// O que volta ao modelo para um pedido de ferramenta, em JSON. Argumento recusado também volta, marcado
/// como erro, para o modelo corrigir o pedido: nenhum pedido fica sem resultado.
/// </summary>
public sealed record ResultadoDeFerramenta(string Id, string Conteudo, bool ComErro);
