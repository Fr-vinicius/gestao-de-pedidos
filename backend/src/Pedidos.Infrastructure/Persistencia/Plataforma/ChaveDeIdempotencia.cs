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
    public static readonly TimeSpan Validade = TimeSpan.FromHours(24);

    public ContaId ContaId { get; } = contaId;

    public Guid Chave { get; } = chave;

    public string Rota { get; } = rota;

    public string HashRequisicao { get; } = hashRequisicao;

    public SituacaoDaChave Situacao { get; private set; } = SituacaoDaChave.EmAndamento;

    public int? StatusHttp { get; private set; }

    public string? Resposta { get; private set; }

    public DateTimeOffset CriadaEm { get; } = criadaEm;

    public DateTimeOffset ExpiraEm { get; } = expiraEm;

    /// <summary>A chave nasce em andamento, sem resposta, e vale por 24 horas a partir de agora.</summary>
    public static ChaveDeIdempotencia Reservar(
        ContaId contaId,
        Guid chave,
        string rota,
        string hashRequisicao,
        DateTimeOffset agora) =>
        new(contaId, chave, rota, hashRequisicao, agora, agora + Validade);

    public bool Venceu(DateTimeOffset agora) => agora >= ExpiraEm;

    /// <summary>A mesma chave só serve à mesma requisição: mesma rota e mesmo conteúdo.</summary>
    public bool EDaRequisicao(string rota, string hashRequisicao) =>
        Rota == rota && HashRequisicao == hashRequisicao;

    public void Concluir(int statusHttp, string resposta)
    {
        Situacao = SituacaoDaChave.Concluida;
        StatusHttp = statusHttp;
        Resposta = resposta;
    }
}
