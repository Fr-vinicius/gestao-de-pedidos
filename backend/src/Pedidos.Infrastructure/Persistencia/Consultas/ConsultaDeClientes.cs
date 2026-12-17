using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Clientes;
using Pedidos.Application.Clientes.ListarClientes;
using Pedidos.Application.Comum;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Consultas;

internal sealed class ConsultaDeClientes(PedidosDbContext contexto) : IConsultaDeClientes
{
    public Task<Pagina<ClienteCadastrado>> ListarAsync(
        FiltroPorNome filtro,
        OrdemDeClientes ordem,
        Paginacao paginacao,
        CancellationToken cancellationToken)
    {
        // O nome é um objeto de valor: a conversão para texto é o que deixa o banco comparar e ordenar
        // por lower(nome), a expressão do índice (conta_id, lower(nome)).
        var clientes = contexto.Clientes.AsNoTracking();

        if (filtro.NomeExato is { } nome)
        {
            clientes = clientes.Where(cliente => ((string)(object)cliente.Nome).ToLower() == nome);
        }

        if (filtro.Trecho is { } trecho)
        {
            clientes = clientes.Where(cliente => ((string)(object)cliente.Nome).ToLower().Contains(trecho));
        }

        return Ordenar(clientes, ordem)
            .Select(cliente => new ClienteCadastrado(cliente.Id, cliente.Nome, cliente.Email, cliente.CriadoEm))
            .PaginarAsync(paginacao, cancellationToken);
    }

    public Task<ClienteCadastrado?> ObterAsync(ClienteId id, CancellationToken cancellationToken) =>
        contexto.Clientes.AsNoTracking()
            .Where(cliente => cliente.Id == id)
            .Select(cliente => new ClienteCadastrado(cliente.Id, cliente.Nome, cliente.Email, cliente.CriadoEm))
            .FirstOrDefaultAsync(cancellationToken);

    // O id desempata na mesma direção: é um UUID v7, que segue a ordem de cadastro, e sem ele dois
    // homônimos poderiam trocar de página entre uma consulta e outra. O e-mail já é guardado em
    // minúsculas; o cliente sem e-mail vai para o fim nas duas direções, porque o Postgres o poria no
    // começo da ordem decrescente.
    private static IQueryable<Cliente> Ordenar(IQueryable<Cliente> clientes, OrdemDeClientes ordem)
    {
        var ordenados = ordem.Campo switch
        {
            CampoDeOrdemDeClientes.Email => Por(
                clientes.OrderBy(cliente => cliente.Email == null),
                cliente => cliente.Email,
                ordem.Decrescente),
            CampoDeOrdemDeClientes.CriadoEm => Por(clientes, cliente => cliente.CriadoEm, ordem.Decrescente),
            _ => Por(clientes, cliente => ((string)(object)cliente.Nome).ToLower(), ordem.Decrescente),
        };

        return ordem.Decrescente ? ordenados.ThenByDescending(cliente => cliente.Id) : ordenados.ThenBy(cliente => cliente.Id);
    }

    private static IOrderedQueryable<Cliente> Por<TChave>(
        IQueryable<Cliente> clientes,
        Expression<Func<Cliente, TChave>> chave,
        bool decrescente) =>
        decrescente ? clientes.OrderByDescending(chave) : clientes.OrderBy(chave);

    private static IOrderedQueryable<Cliente> Por<TChave>(
        IOrderedQueryable<Cliente> clientes,
        Expression<Func<Cliente, TChave>> chave,
        bool decrescente) =>
        decrescente ? clientes.ThenByDescending(chave) : clientes.ThenBy(chave);
}
