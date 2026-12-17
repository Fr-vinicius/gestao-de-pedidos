using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes.ListarClientes;

public sealed class ListarClientesHandler(IContaAtual contaAtual, IConsultaDeClientes consulta)
{
    public async Task<Resultado<Pagina<ClienteCadastrado>>> ExecutarAsync(
        ListarClientesFiltro filtro,
        CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return ErrosDeSessao.Invalida;
        }

        var ordem = OrdemDeClientes.Criar(filtro.Ordem);
        if (ordem.Falhou)
        {
            return ordem.Erro;
        }

        var paginacao = Paginacao.Criar(filtro.Pagina, filtro.Tamanho);
        if (paginacao.Falhou)
        {
            return paginacao.Erro;
        }

        var pagina = await consulta.ListarAsync(
            FiltroPorNome.De(filtro.Busca, filtro.Nome),
            ordem.Valor,
            paginacao.Valor,
            cancellationToken);

        return Resultado.Ok(pagina);
    }
}
