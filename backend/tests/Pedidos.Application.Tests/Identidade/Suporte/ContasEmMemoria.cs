using Pedidos.Application.Identidade;
using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Tests.Identidade.Suporte;

internal sealed class ContasEmMemoria : IContaRepository
{
    public List<Conta> Itens { get; } = [];

    public void Adicionar(Conta conta) => Itens.Add(conta);
}
