using Pedidos.Application.Comum;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes.AlterarCliente;

/// <summary>Troca o nome e o e-mail de um cliente. Os pedidos já feitos guardam o nome do dia da venda e não mudam.</summary>
public sealed class AlterarClienteHandler(
    IContaAtual contaAtual,
    IClienteRepository clientes,
    IUnidadeDeTrabalho unidadeDeTrabalho)
{
    public async Task<Resultado<ClienteCadastrado>> ExecutarAsync(
        AlterarClienteComando comando,
        CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return ErrosDeSessao.Invalida;
        }

        var dados = DadosDoCliente.Criar(comando.Nome, comando.Email);
        if (dados.Falhou)
        {
            return dados.Erro;
        }

        // Na mesma fila da exclusão: quem chega depois de o cliente ser excluído já não o encontra,
        // em vez de gravar em cima de uma linha que deixou de existir.
        await clientes.TravarAsync(comando.Id, cancellationToken);

        var cliente = await clientes.ObterPorIdAsync(comando.Id, cancellationToken);
        if (cliente is null)
        {
            return ErrosDeCliente.NaoEncontrado;
        }

        cliente.Alterar(dados.Valor.Nome, dados.Valor.Email);
        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        return Resultado.Ok(ClienteCadastrado.De(cliente));
    }
}
