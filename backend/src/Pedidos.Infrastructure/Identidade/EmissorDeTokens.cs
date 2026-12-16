using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Pedidos.Application.Identidade;
using Pedidos.Domain.Identidade;

namespace Pedidos.Infrastructure.Identidade;

internal sealed class EmissorDeTokens(IOptions<OpcoesDeJwt> opcoes) : IEmissorDeTokens
{
    private const int BytesDoRefreshToken = 32;

    private readonly OpcoesDeJwt _opcoes = opcoes.Value;
    private readonly JsonWebTokenHandler _jwt = new();

    public AccessToken EmitirAccessToken(Usuario usuario, DateTimeOffset agora)
    {
        var expiraEm = agora + AccessToken.Validade;

        var token = _jwt.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _opcoes.Issuer,
            Audience = _opcoes.Audience,
            IssuedAt = agora.UtcDateTime,
            NotBefore = agora.UtcDateTime,
            Expires = expiraEm.UtcDateTime,
            Claims = new Dictionary<string, object>
            {
                [ClaimsDoAccessToken.Usuario] = usuario.Id.ToString(),
                [ClaimsDoAccessToken.Conta] = usuario.ContaId.ToString(),
                [ClaimsDoAccessToken.Id] = Guid.NewGuid().ToString(),
            },
            SigningCredentials = new SigningCredentials(_opcoes.CriarChave(), SecurityAlgorithms.HmacSha256),
        });

        return new AccessToken(token, expiraEm);
    }

    public RefreshTokenGerado GerarRefreshToken()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(BytesDoRefreshToken));
        return new RefreshTokenGerado(token, HashDoRefreshToken(token));
    }

    // SHA-256 sem sal basta: o token já é aleatório, com 256 bits, e não uma senha que alguém escolheu.
    public string HashDoRefreshToken(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
