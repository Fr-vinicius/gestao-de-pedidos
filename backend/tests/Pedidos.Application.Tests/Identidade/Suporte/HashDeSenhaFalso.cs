using Pedidos.Application.Identidade;
using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Tests.Identidade.Suporte;

/// <summary>Hash legível e sem custo, que anota cada conferência pedida.</summary>
internal sealed class HashDeSenhaFalso : IHashDeSenha
{
    public string HashFalso => "hash-falso";

    public List<(string Hash, string Senha)> Conferencias { get; } = [];

    public string Gerar(Senha senha) => HashDe(senha.Texto);

    public bool Confere(string hash, string senha)
    {
        Conferencias.Add((hash, senha));
        return hash == HashDe(senha);
    }

    public static string HashDe(string senha) => $"hash({senha})";
}
