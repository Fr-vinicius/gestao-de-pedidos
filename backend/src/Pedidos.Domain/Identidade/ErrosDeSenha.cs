using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Identidade;

public static class ErrosDeSenha
{
    public static readonly ErroDeDominio TamanhoInvalido = ErroDeDominio.Validacao(
        "senha.tamanho_invalido",
        $"Senha deve ter de {Senha.TamanhoMinimo} a {Senha.TamanhoMaximo} caracteres.");
}
