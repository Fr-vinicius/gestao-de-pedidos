using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Pedidos.Infrastructure.Identidade;

/// <summary>
/// Chave, emissor e audiência do access token. Quem emite e quem valida leem daqui, para os dois
/// lados nunca divergirem.
/// </summary>
public sealed class OpcoesDeJwt
{
    public const string Secao = "Jwt";

    public const int TamanhoMinimoDaChaveEmBytes = 32;

    // Diferença de relógio aceita entre quem emitiu e quem valida.
    public static readonly TimeSpan Tolerancia = TimeSpan.FromSeconds(30);

    public string SigningKey { get; set; } = string.Empty;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public bool ChaveTemTamanhoMinimo => Encoding.UTF8.GetByteCount(SigningKey) >= TamanhoMinimoDaChaveEmBytes;

    public SymmetricSecurityKey CriarChave() => new(Encoding.UTF8.GetBytes(SigningKey));

    public TokenValidationParameters CriarParametrosDeValidacao() => new()
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = CriarChave(),
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Audience,
        ValidateLifetime = true,
        RequireExpirationTime = true,
        ClockSkew = Tolerancia,
    };
}
