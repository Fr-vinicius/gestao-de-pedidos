using Microsoft.AspNetCore.Identity;
using Pedidos.Application.Identidade;
using Pedidos.Domain.Identidade;

namespace Pedidos.Infrastructure.Identidade;

/// <summary>
/// Hash de senha com o PasswordHasher do ASP.NET Core Identity (PBKDF2 com HMAC-SHA512 e sal por
/// senha), sem carregar o resto do Identity.
/// </summary>
public sealed class HashDeSenha : IHashDeSenha
{
    // O PasswordHasher pede um "usuário" que a implementação padrão nunca lê. Esta classe ocupa o lugar.
    private readonly PasswordHasher<HashDeSenha> _hasher = new();

    public HashDeSenha() => HashFalso = _hasher.HashPassword(this, Guid.NewGuid().ToString());

    public string HashFalso { get; }

    public string Gerar(Senha senha) => _hasher.HashPassword(this, senha.Texto);

    public bool Confere(string hash, string senha) =>
        _hasher.VerifyHashedPassword(this, hash, senha) != PasswordVerificationResult.Failed;
}
