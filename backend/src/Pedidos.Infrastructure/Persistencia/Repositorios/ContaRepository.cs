using Pedidos.Application.Identidade;
using Pedidos.Domain.Identidade;

namespace Pedidos.Infrastructure.Persistencia.Repositorios;

internal sealed class ContaRepository(PedidosDbContext contexto) : IContaRepository
{
    public void Adicionar(Conta conta) => contexto.Contas.Add(conta);
}
