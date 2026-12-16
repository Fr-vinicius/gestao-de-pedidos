using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Conversores;

internal sealed class ClienteIdConverter() : ValueConverter<ClienteId, Guid>(id => id.Valor, valor => new ClienteId(valor));
