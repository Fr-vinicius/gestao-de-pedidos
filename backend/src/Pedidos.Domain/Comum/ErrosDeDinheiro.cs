namespace Pedidos.Domain.Comum;

public static class ErrosDeDinheiro
{
    public static readonly ErroDeDominio DeveSerPositivo =
        ErroDeDominio.Validacao("dinheiro.deve_ser_positivo", "Valor deve ser maior que zero.");

    public static readonly ErroDeDominio CasasDecimais =
        ErroDeDominio.Validacao("dinheiro.casas_decimais", "Use no máximo duas casas decimais.");

    public static readonly ErroDeDominio AcimaDoLimite =
        ErroDeDominio.Validacao("dinheiro.acima_do_limite", "Valor acima do limite de R$ 9.999.999.999,99.");
}
