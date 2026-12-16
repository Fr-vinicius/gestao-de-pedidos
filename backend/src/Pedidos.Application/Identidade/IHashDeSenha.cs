using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Identidade;

public interface IHashDeSenha
{
    /// <summary>
    /// Hash de uma senha que ninguém conhece. O login o confere quando o e-mail não existe, para
    /// gastar o mesmo tempo de uma conferência de verdade.
    /// </summary>
    string HashFalso { get; }

    string Gerar(Senha senha);

    bool Confere(string hash, string senha);
}
