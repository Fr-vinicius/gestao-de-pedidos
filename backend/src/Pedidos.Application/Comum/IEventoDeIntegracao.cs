namespace Pedidos.Application.Comum;

/// <summary>
/// Mensagem pública, publicada na fila. É contrato: os nomes e a versão só mudam junto com
/// docs/API.md ("Mensagens na fila"). O evento de domínio que a origina é interno e pode mudar à vontade.
/// </summary>
public interface IEventoDeIntegracao
{
    string EventType { get; }

    Guid CorrelationId { get; }

    int Versao { get; }

    Guid ContaId { get; }
}
