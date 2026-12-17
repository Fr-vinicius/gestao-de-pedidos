using System.Text.Json;
using System.Text.Json.Nodes;
using Pedidos.Application.Analises.Ferramentas;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Analises.ResponderPergunta;

/// <summary>
/// Responde uma pergunta sobre os pedidos da conta pelo laço de ferramentas, escrito aqui e não no SDK,
/// para os limites serem do servidor: no máximo <see cref="MaximoDeRodadas"/> rodadas de ferramenta e
/// <see cref="TempoLimite"/> no total, contados pelo relógio injetado.
/// </summary>
public sealed class ResponderPerguntaHandler(
    IContaAtual contaAtual,
    IModeloDeLinguagem modelo,
    FerramentasDeAnalise ferramentas,
    TimeProvider relogio)
{
    public const int MaximoDeRodadas = 8;

    public const string NotaDeRepeticao = "Mesma consulta já feita nesta pergunta; resultado anterior repetido.";

    public static readonly TimeSpan TempoLimite = TimeSpan.FromSeconds(20);

    public async Task<Resultado<RespostaDaPergunta>> ExecutarAsync(
        ResponderPerguntaComando comando,
        CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return ErrosDeSessao.Invalida;
        }

        var pergunta = TextoDaPergunta.Validar(comando.Pergunta);
        if (pergunta.Falhou)
        {
            return pergunta.Erro;
        }

        var conversa = modelo.IniciarConversa(
            new InstrucoesDaConversa(
                PromptDoSistema.Texto,
                PromptDoSistema.Contexto(new CalendarioDeAnalise(relogio).Hoje),
                ferramentas.Definicoes,
                pergunta.Valor));
        if (conversa.Falhou)
        {
            return conversa.Erro;
        }

        var prazo = relogio.GetUtcNow() + TempoLimite;
        var consultas = new List<ConsultaUsada>();
        var feitas = new List<ChamadaFeita>();
        var uso = UsoDeTokens.Nenhum;
        IReadOnlyList<ResultadoDeFerramenta> resultados = [];

        for (var rodada = 0; ; rodada++)
        {
            var restante = prazo - relogio.GetUtcNow();
            if (restante <= TimeSpan.Zero)
            {
                return ErrosDePerguntas.TempoEsgotado;
            }

            var volta = await conversa.Valor.EnviarAsync(resultados, restante, cancellationToken);
            if (volta.Falhou)
            {
                return volta.Erro;
            }

            uso += volta.Valor.Uso;
            switch (volta.Valor.Fim)
            {
                case FimDaVolta.Ferramentas when rodada == MaximoDeRodadas:
                    return ErrosDePerguntas.LimiteDeConsultas;

                case FimDaVolta.Ferramentas:
                    resultados = await ConsultarAsync(volta.Valor.PedidosDeFerramenta, consultas, feitas, cancellationToken);
                    break;

                case FimDaVolta.Cortada:
                    return ErrosDePerguntas.RespostaIncompleta;

                // A recusa do provedor vem com sucesso no HTTP: a pessoa recebe a mesma resposta da pergunta fora do assunto.
                case FimDaVolta.Recusa:
                    return Resultado.Ok(new RespostaDaPergunta(PromptDoSistema.ForaDoEscopo, consultas, uso, rodada + 1));

                default:
                {
                    var texto = string.IsNullOrWhiteSpace(volta.Valor.Texto) ? PromptDoSistema.ForaDoEscopo : volta.Valor.Texto.Trim();
                    return Resultado.Ok(new RespostaDaPergunta(texto, consultas, uso, rodada + 1));
                }
            }
        }
    }

    // Uma por vez: as consultas dividem a conexão da requisição. Todos os resultados voltam juntos, na
    // mesma mensagem, inclusive os recusados, para o modelo corrigir o argumento. A chamada igual a uma já
    // feita nesta pergunta não roda de novo: volta o mesmo resultado, ou o mesmo erro, avisando que é
    // repetição, e a rodada conta no limite. Sem isso, o modelo chegou a repetir a mesma consulta dez vezes.
    private async Task<IReadOnlyList<ResultadoDeFerramenta>> ConsultarAsync(
        IReadOnlyList<PedidoDeFerramenta> pedidos,
        List<ConsultaUsada> consultas,
        List<ChamadaFeita> feitas,
        CancellationToken cancellationToken)
    {
        var resultados = new List<ResultadoDeFerramenta>(pedidos.Count);
        foreach (var pedido in pedidos)
        {
            if (feitas.Find(feita => feita.Repete(pedido)) is { } anterior)
            {
                resultados.Add(anterior.Resultado.Falhou
                    ? Recusado(pedido, ErrosDeArgumento.ChamadaRepetida(anterior.Resultado.Erro))
                    : new ResultadoDeFerramenta(pedido.Id, ComNotaDeRepeticao(anterior.Resultado.Valor), ComErro: false));
                continue;
            }

            var resultado = await ferramentas.ExecutarAsync(pedido, cancellationToken);
            feitas.Add(new ChamadaFeita(pedido.Nome, pedido.Argumentos, resultado));
            if (resultado.Falhou)
            {
                resultados.Add(Recusado(pedido, resultado.Erro));
                continue;
            }

            consultas.Add(new ConsultaUsada(pedido.Nome, pedido.Argumentos, resultado.Valor));
            resultados.Add(new ResultadoDeFerramenta(pedido.Id, resultado.Valor.GetRawText(), ComErro: false));
        }

        return resultados;
    }

    private static ResultadoDeFerramenta Recusado(PedidoDeFerramenta pedido, ErroDeDominio erro) =>
        new(pedido.Id, FerramentasDeAnalise.Escrever(new { erro = erro.Mensagem }), ComErro: true);

    // A nota vem antes dos campos do resultado, que ficam como estavam: o modelo lê o mesmo número.
    private static string ComNotaDeRepeticao(JsonElement resultado)
    {
        var comNota = new JsonObject { ["nota"] = NotaDeRepeticao };
        foreach (var campo in resultado.EnumerateObject())
        {
            comNota[campo.Name] = JsonNode.Parse(campo.Value.GetRawText());
        }

        return FerramentasDeAnalise.Escrever(comNota);
    }

    // Os argumentos comparados como JSON, campo a campo: a ordem dos campos e os espaços não contam.
    private sealed record ChamadaFeita(string Nome, JsonElement Argumentos, Resultado<JsonElement> Resultado)
    {
        public bool Repete(PedidoDeFerramenta pedido) =>
            pedido.Nome == Nome && JsonElement.DeepEquals(pedido.Argumentos, Argumentos);
    }
}
