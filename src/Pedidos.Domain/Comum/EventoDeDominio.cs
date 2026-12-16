namespace Pedidos.Domain.Comum;

/// <summary>
/// Fato que aconteceu dentro de um agregado. É interno ao domínio: o que sai para a fila é o evento
/// de integração, convertido a partir deste na gravação.
/// </summary>
public abstract record EventoDeDominio(DateTimeOffset OcorridoEm);
