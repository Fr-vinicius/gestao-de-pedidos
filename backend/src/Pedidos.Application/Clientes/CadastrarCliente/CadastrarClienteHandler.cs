using Pedidos.Application.Comum;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes.CadastrarCliente;

/// <summary>Cadastra um cliente na conta da sessão. O nome não é único: a conta pode ter homônimos.</summary>
public sealed class CadastrarClienteHandler(
    IContaAtual contaAtual,
    IClienteRepository clientes,
    IGeradorDeId ids,
    IUnidadeDeTrabalho unidadeDeTrabalho,
    TimeProvider relogio)
{
    public async Task<Resultado<ClienteCadastrado>> ExecutarAsync(
        CadastrarClienteComando comando,
        CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is not { } conta)
        {
            return ErrosDeSessao.Invalida;
        }

        var dados = DadosDoCliente.Criar(comando.Nome, comando.Email);
        if (dados.Falhou)
        {
            return dados.Erro;
        }

        var cliente = Cliente.Cadastrar(
            new ClienteId(ids.Novo()),
            conta,
            dados.Valor.Nome,
            dados.Valor.Email,
            relogio.GetUtcNow());

        clientes.Adicionar(cliente);
        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        return Resultado.Ok(ClienteCadastrado.De(cliente));
    }
}
