namespace Pedidos.Domain.Comum;

public static class ErrosDeEmail
{
    public static readonly ErroDeDominio Invalido =
        ErroDeDominio.Validacao("email.invalido", "E-mail inválido. Use o formato nome@dominio.com.");
}
