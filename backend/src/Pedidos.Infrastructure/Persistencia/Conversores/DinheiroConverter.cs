using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Conversores;

// A volta passa pela fábrica do domínio: valor gravado fora da regra é dado corrompido e para a leitura.
internal sealed class DinheiroConverter() : ValueConverter<Dinheiro, decimal>(
    dinheiro => dinheiro.Valor,
    valor => Dinheiro.Criar(valor).Valor);
