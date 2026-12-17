using Anthropic;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pedidos.Application.Analises;
using Pedidos.Application.Analises.ResponderPergunta;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.IA;

/// <summary>
/// A Claude API pelo SDK oficial. O cliente nasce uma vez, com a chave da configuração, e só existe com
/// ela: sem chave, nenhuma chamada sai, e a pergunta é recusada como módulo desligado.
/// </summary>
internal sealed class ModeloClaude : IModeloDeLinguagem, IDisposable
{
    private readonly AnthropicClient? _cliente;
    private readonly string _modelo;
    private readonly ILogger<ModeloClaude> _logger;

    public ModeloClaude(IOptions<OpcoesDaIa> opcoes, ILogger<ModeloClaude> logger)
    {
        _modelo = opcoes.Value.Modelo;
        _logger = logger;

        // O teto da pergunta inteira é do caso de uso; o do cliente só impede uma chamada de passar dele.
        // As novas tentativas do SDK ficam, dentro desse prazo: não há laço de retry aqui.
        _cliente = string.IsNullOrWhiteSpace(opcoes.Value.ChaveDaApi)
            ? null
            : new AnthropicClient { ApiKey = opcoes.Value.ChaveDaApi, Timeout = ResponderPerguntaHandler.TempoLimite };
    }

    public bool Ativo => _cliente is not null;

    public Resultado<IConversaComModelo> IniciarConversa(InstrucoesDaConversa instrucoes)
    {
        if (_cliente is null)
        {
            return ErrosDePerguntas.Desativado;
        }

        return Resultado.Ok<IConversaComModelo>(new ConversaComClaude(_cliente, _modelo, instrucoes, _logger));
    }

    public void Dispose() => _cliente?.Dispose();
}
