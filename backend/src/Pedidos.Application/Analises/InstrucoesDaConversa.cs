namespace Pedidos.Application.Analises;

/// <summary>
/// O que abre uma conversa: as instruções fixas do servidor, o contexto do dia (a data de hoje), as
/// ferramentas e a pergunta, que é dado e não instrução. O contexto vai num bloco de sistema separado,
/// depois das instruções fixas, para elas continuarem idênticas entre as requisições.
/// </summary>
public sealed record InstrucoesDaConversa(string Sistema, string Contexto, IReadOnlyList<DefinicaoDeFerramenta> Ferramentas, string Pergunta);
