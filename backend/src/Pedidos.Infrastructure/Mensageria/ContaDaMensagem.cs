using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// A conta da sessão no worker: a da mensagem em processamento, definida antes de qualquer acesso ao
/// banco. Vai para a conexão, para o Row Level Security, como a conta do token vai na API.
/// </summary>
internal sealed class ContaDaMensagem : IContaAtual
{
    public ContaId? ContaId { get; private set; }

    public void Definir(ContaId conta) => ContaId = conta;
}
