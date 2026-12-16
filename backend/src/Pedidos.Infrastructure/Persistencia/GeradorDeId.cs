using Pedidos.Application.Comum;

namespace Pedidos.Infrastructure.Persistencia;

// UUID v7: a parte de tempo vem do relógio injetado, e os ids nascem na ordem de criação.
internal sealed class GeradorDeId(TimeProvider relogio) : IGeradorDeId
{
    public Guid Novo() => Guid.CreateVersion7(relogio.GetUtcNow());
}
