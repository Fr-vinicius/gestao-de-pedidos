using Microsoft.Extensions.Logging;

namespace Pedidos.Infrastructure.IA;

// O texto da pergunta e o da resposta nunca entram no log: só o modelo, o fim, os tokens e o tempo.
internal static partial class LogDaIa
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Chamada ao provedor de IA concluída: modelo {Modelo}, fim {Fim}, {TokensDeEntrada} tokens de entrada e {TokensDeSaida} de saída, em {Milissegundos} ms.")]
    public static partial void ChamadaConcluida(
        this ILogger logger,
        string modelo,
        string fim,
        long tokensDeEntrada,
        long tokensDeSaida,
        double milissegundos);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Provedor de IA sem resposta no prazo: modelo {Modelo}, {Milissegundos} ms.")]
    public static partial void ProvedorSemResposta(this ILogger logger, string modelo, double milissegundos);

    [LoggerMessage(Level = LogLevel.Error, Message = "Provedor de IA recusou a chamada: modelo {Modelo}, status {Status}.")]
    public static partial void ProvedorRecusouChamada(this ILogger logger, Exception excecao, string modelo, int status);

    [LoggerMessage(Level = LogLevel.Error, Message = "Falha na chamada ao provedor de IA: modelo {Modelo}.")]
    public static partial void ProvedorFalhou(this ILogger logger, Exception excecao, string modelo);
}
