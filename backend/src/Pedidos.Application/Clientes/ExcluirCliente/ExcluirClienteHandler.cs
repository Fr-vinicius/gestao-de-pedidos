using Pedidos.Application.Comum;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes.ExcluirCliente;

/// <summary>Exclui um cliente que não tem pedido. Cliente com pedido fica: o pedido aponta para ele.</summary>
public sealed class ExcluirClienteHandler(
    IContaAtual contaAtual,
    IClienteRepository clientes,
    IUnidadeDeTrabalho unidadeDeTrabalho)
{
    public async Task<Resultado> ExecutarAsync(ClienteId id, CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return Resultado.Falha(ErrosDeSessao.Invalida);
        }

        // A conferência e a exclusão rodam sob a trava do cliente. Quem cria um pedido para ele pede a
        // mesma trava: ou o pedido chega antes e a exclusão é recusada aqui, ou chega depois e já não
        // encontra o cliente. Nenhum dos dois esbarra na chave estrangeira do banco.
        await clientes.TravarAsync(id, cancellationToken);

        var cliente = await clientes.ObterPorIdAsync(id, cancellationToken);
        if (cliente is null)
        {
            return Resultado.Falha(ErrosDeCliente.NaoEncontrado);
        }

        if (await clientes.TemPedidosAsync(id, cancellationToken))
        {
            return Resultado.Falha(ErrosDeCliente.ComPedidos);
        }

        clientes.Remover(cliente);
        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        return Resultado.Ok();
    }
}
