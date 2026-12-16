using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// Access token montado pelo teste, para os casos que a API nunca emite: vencido, de outro emissor,
/// para outra audiência ou assinado com outra chave.
/// </summary>
internal static class TokenDeTeste
{
    public static string Emitir(
        Guid usuarioId,
        Guid contaId,
        DateTime expiraEm,
        string emissor = ApiFactory.Emissor,
        string audiencia = ApiFactory.Audiencia,
        string chave = ApiFactory.ChaveDeTeste) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = emissor,
            Audience = audiencia,
            NotBefore = expiraEm.AddMinutes(-15),
            IssuedAt = expiraEm.AddMinutes(-15),
            Expires = expiraEm,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = usuarioId.ToString(),
                ["conta_id"] = contaId.ToString(),
                ["jti"] = Guid.NewGuid().ToString(),
            },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave)),
                SecurityAlgorithms.HmacSha256),
        });
}
