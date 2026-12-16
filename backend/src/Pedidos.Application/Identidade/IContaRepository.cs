using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Identidade;

public interface IContaRepository
{
    void Adicionar(Conta conta);
}
