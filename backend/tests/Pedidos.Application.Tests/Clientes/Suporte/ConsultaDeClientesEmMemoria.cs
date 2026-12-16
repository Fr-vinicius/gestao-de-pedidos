using Pedidos.Application.Clientes;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Tests.Clientes.Suporte;

internal sealed class ConsultaDeClientesEmMemoria(ClientesEmMemoria clientes) : IConsultaDeClientes
{
    public Task<Pagina<ClienteCadastrado>> ListarAsync(
        FiltroPorNome filtro,
        Paginacao paginacao,
        CancellationToken cancellationToken)
    {
        var encontrados = clientes.DaContaDaSessao
            .Where(cliente => filtro.NomeExato is null || EmMinusculas(cliente.Nome) == filtro.NomeExato)
            .Where(cliente => filtro.Trecho is null || EmMinusculas(cliente.Nome).Contains(filtro.Trecho))
            .OrderBy(cliente => EmMinusculas(cliente.Nome), StringComparer.Ordinal)
            .ThenBy(cliente => cliente.Id.Valor)
            .Select(ClienteCadastrado.De)
            .ToList();

        var itens = encontrados.Skip(paginacao.Pular).Take(paginacao.Tamanho).ToList();

        return Task.FromResult(new Pagina<ClienteCadastrado>(itens, encontrados.Count, paginacao));
    }

    public Task<ClienteCadastrado?> ObterAsync(ClienteId id, CancellationToken cancellationToken) =>
        Task.FromResult(clientes.DaContaDaSessao.Where(cliente => cliente.Id == id).Select(ClienteCadastrado.De).SingleOrDefault());

    private static string EmMinusculas(NomeDoCliente nome) => nome.Valor.ToLowerInvariant();
}
