using Pedidos.Application.Analises.ResponderPergunta;

namespace Pedidos.Api.Endpoints.Analises;

/// <summary>O texto e as consultas que sustentam os números dele, com os argumentos e os resultados como o modelo os viu.</summary>
public sealed record RespostaDaPerguntaResponse(string Resposta, IReadOnlyList<ConsultaUsadaResponse> Consultas)
{
    public static RespostaDaPerguntaResponse De(RespostaDaPergunta resposta) =>
        new(resposta.Texto, [.. resposta.Consultas.Select(consulta => new ConsultaUsadaResponse(consulta.Ferramenta, consulta.Argumentos, consulta.Resultado))]);
}
