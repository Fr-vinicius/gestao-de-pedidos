using Pedidos.Api.Endpoints.Validacao;

namespace Pedidos.Api.Endpoints.Analises;

public sealed record PerguntaRequest([property: PerguntaValida] string? Pergunta);
