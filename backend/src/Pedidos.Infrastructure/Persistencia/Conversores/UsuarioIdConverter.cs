using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Conversores;

internal sealed class UsuarioIdConverter() : ValueConverter<UsuarioId, Guid>(id => id.Valor, valor => new UsuarioId(valor));
