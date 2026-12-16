using Pedidos.Domain.Comum;

namespace Pedidos.Application.Comum;

/// <summary>
/// As Idempotency-Keys da conta da sessão. Uma chave vale por 24 horas e pertence a uma requisição só:
/// repetir a mesma requisição devolve a mesma resposta, sem criar nada de novo.
/// </summary>
public interface IRegistroDeIdempotencia
{
    /// <summary>
    /// Reserva a chave para esta requisição. Falha quando outra requisição com a mesma chave ainda está
    /// em andamento, ou quando a chave já foi usada em outra rota ou com outro conteúdo. Depois de
    /// reservar uma chave nova, quem chamou termina com <see cref="GuardarRespostaAsync"/> ou
    /// <see cref="LiberarAsync"/>.
    /// </summary>
    Task<Resultado<ReservaDeChave>> ReservarAsync(
        Guid chave,
        string rota,
        string hashDaRequisicao,
        CancellationToken cancellationToken);

    /// <summary>
    /// Guarda a resposta e confirma, de uma vez só, a chave, a resposta e tudo o que o caso de uso gravou.
    /// </summary>
    Task GuardarRespostaAsync(RespostaGuardada resposta, CancellationToken cancellationToken);

    /// <summary>Desfaz tudo o que a requisição gravou e deixa a chave livre para uma nova tentativa.</summary>
    Task LiberarAsync(CancellationToken cancellationToken);
}
