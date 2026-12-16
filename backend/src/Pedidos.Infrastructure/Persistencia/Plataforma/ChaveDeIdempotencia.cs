using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Plataforma;

/// <summary>
/// Uma Idempotency-Key recebida por uma conta. Guarda o hash do corpo e a resposta, para o reenvio da
/// mesma requisição devolver o mesmo resultado sem criar nada de novo.
/// </summary>
public sealed class ChaveDeIdempotencia(
    ContaId contaId,
    Guid chave,
    string rota,
    string hashRequisicao,
    DateTimeOffset criadaEm,
    DateTimeOffset expiraEm)
{
    public ContaId ContaId { get; } = contaId;

    public Guid Chave { get; } = chave;

    public string Rota { get; } = rota;

    public string HashRequisicao { get; } = hashRequisicao;

    public SituacaoDaChave Situacao { get; } = SituacaoDaChave.EmAndamento;

    public int? StatusHttp { get; }

    public string? Resposta { get; }

    public DateTimeOffset CriadaEm { get; } = criadaEm;

    public DateTimeOffset ExpiraEm { get; } = expiraEm;
}
