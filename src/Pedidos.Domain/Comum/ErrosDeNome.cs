namespace Pedidos.Domain.Comum;

public static class ErrosDeNome
{
    public static readonly ErroDeDominio Obrigatorio =
        ErroDeDominio.Validacao("nome.obrigatorio", "Campo obrigatório.");

    public static readonly ErroDeDominio MuitoLongo =
        ErroDeDominio.Validacao("nome.muito_longo", $"Use no máximo {TextoDeNome.TamanhoMaximo} caracteres.");
}
