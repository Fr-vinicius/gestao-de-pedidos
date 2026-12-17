using Pedidos.Application.Analises.ResponderPergunta;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Analises;

/// <summary>
/// Por que uma pergunta foi recusada ou ficou sem resposta. Fora o texto inválido, todos dizem que o
/// módulo não conseguiu responder agora, e por isso têm o mesmo tipo: a pergunta pode ser feita de novo.
/// </summary>
public static class ErrosDePerguntas
{
    public static readonly ErroDeDominio PerguntaObrigatoria =
        ErroDeDominio.Validacao("pergunta.obrigatoria", "Campo obrigatório.");

    public static readonly ErroDeDominio PerguntaMuitoLonga =
        ErroDeDominio.Validacao("pergunta.muito_longa", $"Use no máximo {TextoDaPergunta.TamanhoMaximo} caracteres.");

    public static readonly ErroDeDominio Desativado = ErroDeDominio.Indisponivel(
        "perguntas.desativado",
        "Módulo de perguntas desativado. Configurar a chave do provedor no .env.");

    public static readonly ErroDeDominio ProvedorIndisponivel = ErroDeDominio.Indisponivel(
        "perguntas.provedor_indisponivel",
        "Provedor de IA indisponível. Tentar novamente em instantes.");

    public static readonly ErroDeDominio TempoEsgotado = ErroDeDominio.Indisponivel(
        "perguntas.tempo_esgotado",
        "Pergunta sem resposta em 20 segundos. Tentar novamente em instantes.");

    public static readonly ErroDeDominio LimiteDeConsultas = ErroDeDominio.Indisponivel(
        "perguntas.limite_de_consultas",
        "Pergunta sem resposta depois de 8 consultas. Refazer a pergunta de forma mais direta.");

    public static readonly ErroDeDominio RespostaIncompleta = ErroDeDominio.Indisponivel(
        "perguntas.resposta_incompleta",
        "Resposta cortada no limite de tamanho. Refazer a pergunta de forma mais direta.");
}
