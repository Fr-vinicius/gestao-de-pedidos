using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Conversores;

internal sealed class ProdutoIdConverter() : ValueConverter<ProdutoId, Guid>(id => id.Valor, valor => new ProdutoId(valor));
