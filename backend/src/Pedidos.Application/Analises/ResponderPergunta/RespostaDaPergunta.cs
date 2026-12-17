namespace Pedidos.Application.Analises.ResponderPergunta;

/// <summary>
/// O texto da resposta e as consultas que sustentam os números dela, para quem lê poder conferir. O uso
/// de tokens e as voltas vão só para o log.
/// </summary>
public sealed record RespostaDaPergunta(string Texto, IReadOnlyList<ConsultaUsada> Consultas, UsoDeTokens Uso, int Voltas);
