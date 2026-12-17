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
            new InstrucoesDaConversa(PromptDoSistema.Texto, ferramentas.Definicoes, pergunta.Valor));
        if (conversa.Falhou)
        {
            return conversa.Erro;
        }

        var prazo = relogio.GetUtcNow() + TempoLimite;
        var consultas = new List<ConsultaUsada>();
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
                    resultados = await ConsultarAsync(volta.Valor.PedidosDeFerramenta, consultas, cancellationToken);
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
    // mesma mensagem, inclusive os recusados, para o modelo corrigir o argumento.
    private async Task<IReadOnlyList<ResultadoDeFerramenta>> ConsultarAsync(
        IReadOnlyList<PedidoDeFerramenta> pedidos,
        List<ConsultaUsada> consultas,
        CancellationToken cancellationToken)
    {
        var resultados = new List<ResultadoDeFerramenta>(pedidos.Count);
        foreach (var pedido in pedidos)
        {
            var resultado = await ferramentas.ExecutarAsync(pedido, cancellationToken);
            if (resultado.Falhou)
            {
                resultados.Add(new ResultadoDeFerramenta(pedido.Id, FerramentasDeAnalise.Escrever(new { erro = resultado.Erro.Mensagem }), ComErro: true));
                continue;
            }

            consultas.Add(new ConsultaUsada(pedido.Nome, pedido.Argumentos, resultado.Valor));
            resultados.Add(new ResultadoDeFerramenta(pedido.Id, resultado.Valor.GetRawText(), ComErro: false));
        }

        return resultados;
    }
}
