namespace Pedidos.Domain.Comum;

/// <summary>Nome de um produto: não vazio, até 120 caracteres, sem espaços nas pontas nem repetidos.</summary>
public sealed record NomeDoProduto
{
    private NomeDoProduto(string valor) => Valor = valor;

    public string Valor { get; }

    public static Resultado<NomeDoProduto> Criar(string? valor)
    {
        var texto = TextoDeNome.Validar(valor);
        return texto.Falhou ? texto.Erro : Resultado.Ok(new NomeDoProduto(texto.Valor));
    }

    public override string ToString() => Valor;
}
