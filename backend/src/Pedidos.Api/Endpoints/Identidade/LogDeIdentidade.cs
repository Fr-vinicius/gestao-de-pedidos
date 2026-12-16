namespace Pedidos.Api.Endpoints.Identidade;

// Nenhuma mensagem leva senha nem token, e o e-mail entra sempre mascarado.
internal static partial class LogDeIdentidade
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Conta registrada para {Email}.")]
    public static partial void ContaRegistrada(this ILogger logger, string email);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Login recusado para {Email}: {Codigo}.")]
    public static partial void LoginRecusado(this ILogger logger, string email, string codigo);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Renovação de sessão recusada: {Codigo}.")]
    public static partial void RenovacaoRecusada(this ILogger logger, string codigo);
}
