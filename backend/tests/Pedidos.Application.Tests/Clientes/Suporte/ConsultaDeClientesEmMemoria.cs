using Pedidos.Application.Clientes;
using Pedidos.Application.Clientes.ListarClientes;
using Pedidos.Application.Comum;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Tests.Clientes.Suporte;

internal sealed class ConsultaDeClientesEmMemoria(ClientesEmMemoria clientes) : IConsultaDeClientes
{
    public Task<Pagina<ClienteCadastrado>> ListarAsync(
        FiltroPorNome filtro,
        OrdemDeClientes ordem,
        Paginacao paginacao,
        CancellationToken cancellationToken)
    {
        var filtrados = clientes.DaContaDaSessao
            .Where(cliente => filtro.NomeExato is null || EmMinusculas(cliente.Nome) == filtro.NomeExato)
            .Where(cliente => filtro.Trecho is null || EmMinusculas(cliente.Nome).Contains(filtro.Trecho));

        var encontrados = Ordenar(filtrados, ordem).Select(ClienteCadastrado.De).ToList();

        var itens = encontrados.Skip(paginacao.Pular).Take(paginacao.Tamanho).ToList();

        return Task.FromResult(new Pagina<ClienteCadastrado>(itens, encontrados.Count, paginacao));
    }

    public Task<ClienteCadastrado?> ObterAsync(ClienteId id, CancellationToken cancellationToken) =>
        Task.FromResult(clientes.DaContaDaSessao.Where(cliente => cliente.Id == id).Select(ClienteCadastrado.De).SingleOrDefault());

    private static string EmMinusculas(NomeDoCliente nome) => nome.Valor.ToLowerInvariant();

    // O cliente sem e-mail fica no fim nas duas direções, como no banco.
    private static IEnumerable<Cliente> Ordenar(IEnumerable<Cliente> clientes, OrdemDeClientes ordem)
    {
        Func<Cliente, IComparable> chave = ordem.Campo switch
        {
            CampoDeOrdemDeClientes.Email => cliente => cliente.Email?.Endereco ?? string.Empty,
            CampoDeOrdemDeClientes.CriadoEm => cliente => cliente.CriadoEm,
            _ => cliente => EmMinusculas(cliente.Nome),
        };

        var semEmailNoFim = clientes.OrderBy(cliente => ordem.Campo == CampoDeOrdemDeClientes.Email && cliente.Email is null);

        return ordem.Decrescente
            ? semEmailNoFim.ThenByDescending(chave).ThenByDescending(cliente => cliente.Id.Valor)
            : semEmailNoFim.ThenBy(chave).ThenBy(cliente => cliente.Id.Valor);
    }
}
