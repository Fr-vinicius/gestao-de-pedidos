namespace Pedidos.Api.Endpoints.Analises;

// Só o que serve para operar o módulo: as ferramentas, as voltas, os tokens e o tempo. A pergunta e a
// resposta ficam fora do log, porque o texto é da pessoa.
internal static partial class LogDePerguntas
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Pergunta respondida em {Milissegundos} ms e {Voltas} voltas, com as ferramentas [{Ferramentas}]: {TokensDeEntrada} tokens de entrada e {TokensDeSaida} de saída.")]
    public static partial void PerguntaRespondida(
        this ILogger logger,
        double milissegundos,
        int voltas,
        string ferramentas,
        long tokensDeEntrada,
        long tokensDeSaida);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Pergunta sem resposta em {Milissegundos} ms: {Codigo}.")]
    public static partial void PerguntaSemResposta(this ILogger logger, double milissegundos, string codigo);
}
