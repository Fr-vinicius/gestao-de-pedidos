namespace Pedidos.Application.Comum;

/// <summary>
/// Confirma, de uma vez, tudo o que o caso de uso alterou nos agregados. Ou tudo é gravado, ou nada.
/// </summary>
public interface IUnidadeDeTrabalho
{
    Task SalvarAsync(CancellationToken cancellationToken);

    /// <summary>
    /// O que só pode acontecer com a gravação confirmada, como contar uma métrica. Roda uma vez, logo
    /// depois do commit, e é descartado se a gravação for desfeita. Chamar antes de <see cref="SalvarAsync"/>:
    /// sem transação reservada, é ali que o commit acontece.
    /// </summary>
    void DepoisDeConfirmar(Action acao);
}
