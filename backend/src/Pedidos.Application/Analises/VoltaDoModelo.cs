namespace Pedidos.Application.Analises;

/// <summary>
/// O que o modelo devolveu numa volta: como ela terminou, o texto e as ferramentas que ele pediu. O
/// texto só vale como resposta quando a volta termina em <see cref="FimDaVolta.Resposta"/>.
/// </summary>
public sealed record VoltaDoModelo(
    FimDaVolta Fim,
    string Texto,
    IReadOnlyList<PedidoDeFerramenta> PedidosDeFerramenta,
    UsoDeTokens Uso);
