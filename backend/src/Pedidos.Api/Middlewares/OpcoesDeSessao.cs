namespace Pedidos.Api.Middlewares;

public sealed class OpcoesDeSessao
{
    public const string Secao = "Sessao";

    /// <summary>De onde o navegador pode renovar a sessão, no formato do header Origin (esquema, host e porta).</summary>
    public string[] OrigensPermitidas { get; init; } = [];
}
