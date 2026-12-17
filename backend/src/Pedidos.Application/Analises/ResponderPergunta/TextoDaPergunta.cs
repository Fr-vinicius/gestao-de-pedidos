using Pedidos.Domain.Comum;

namespace Pedidos.Application.Analises.ResponderPergunta;

/// <summary>A pergunta como vai ao modelo: sem espaços nas pontas, não vazia e curta.</summary>
public static class TextoDaPergunta
{
    public const int TamanhoMaximo = 300;

    public static Resultado<string> Validar(string? valor)
    {
        var texto = valor?.Trim() ?? string.Empty;

        if (texto.Length == 0)
        {
            return ErrosDePerguntas.PerguntaObrigatoria;
        }

        return texto.Length > TamanhoMaximo ? ErrosDePerguntas.PerguntaMuitoLonga : Resultado.Ok(texto);
    }
}
