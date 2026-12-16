namespace Pedidos.Domain.Comum;

/// <summary>Nome de um cliente: não vazio, até 120 caracteres, sem espaços nas pontas nem repetidos.</summary>
public sealed record NomeDoCliente
{
    private NomeDoCliente(string valor) => Valor = valor;

    public string Valor { get; }

    public static Resultado<NomeDoCliente> Criar(string? valor)
    {
        var texto = TextoDeNome.Validar(valor);
        return texto.Falhou ? texto.Erro : Resultado.Ok(new NomeDoCliente(texto.Valor));
    }

    public override string ToString() => Valor;
}
