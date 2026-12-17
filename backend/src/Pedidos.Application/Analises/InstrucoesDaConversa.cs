namespace Pedidos.Application.Analises;

/// <summary>O que abre uma conversa: as instruções fixas do servidor, as ferramentas e a pergunta, que é dado e não instrução.</summary>
public sealed record InstrucoesDaConversa(string Sistema, IReadOnlyList<DefinicaoDeFerramenta> Ferramentas, string Pergunta);
