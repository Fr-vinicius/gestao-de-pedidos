using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Conversores;

internal sealed class PedidoIdConverter() : ValueConverter<PedidoId, Guid>(id => id.Valor, valor => new PedidoId(valor));
