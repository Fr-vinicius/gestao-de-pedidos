using Pedidos.Application.Comum;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes.ObterCliente;

public sealed class ObterClienteHandler(IContaAtual contaAtual, IConsultaDeClientes consulta)
{
    public async Task<Resultado<ClienteCadastrado>> ExecutarAsync(ClienteId id, CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return ErrosDeSessao.Invalida;
        }

        // Cliente de outra conta não aparece na consulta: a resposta é a mesma de um id que não existe.
        var cliente = await consulta.ObterAsync(id, cancellationToken);

        return cliente is null ? ErrosDeCliente.NaoEncontrado : Resultado.Ok(cliente);
    }
}
