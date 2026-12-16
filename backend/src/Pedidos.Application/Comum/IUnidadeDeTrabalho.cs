namespace Pedidos.Application.Comum;

/// <summary>
/// Confirma, de uma vez, tudo o que o caso de uso alterou nos agregados. Ou tudo é gravado, ou nada.
/// </summary>
public interface IUnidadeDeTrabalho
{
    Task SalvarAsync(CancellationToken cancellationToken);
}
