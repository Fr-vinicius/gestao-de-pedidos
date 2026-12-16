using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Conversores;

internal sealed class ContaIdConverter() : ValueConverter<ContaId, Guid>(id => id.Valor, valor => new ContaId(valor));
