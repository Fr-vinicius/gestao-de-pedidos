namespace Pedidos.Domain.Comum;

/// <summary>Valor em reais, sempre maior que zero e com no máximo duas casas decimais.</summary>
public sealed record Dinheiro
{
    // Teto de numeric(12,2), o tipo da coluna no banco.
    public const decimal Maximo = 9_999_999_999.99m;

    private Dinheiro(decimal valor) => Valor = valor;

    public decimal Valor { get; }

    public static Resultado<Dinheiro> Criar(decimal valor)
    {
        if (valor <= 0)
        {
            return ErrosDeDinheiro.DeveSerPositivo;
        }

        // Valor com mais de duas casas é recusado, nunca arredondado: arredondar mudaria em silêncio o que foi informado.
        if (decimal.Round(valor, 2) != valor)
        {
            return ErrosDeDinheiro.CasasDecimais;
        }

        if (valor > Maximo)
        {
            return ErrosDeDinheiro.AcimaDoLimite;
        }

        return Resultado.Ok(new Dinheiro(valor));
    }

    public override string ToString() => Valor.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
}
