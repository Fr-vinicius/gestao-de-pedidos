using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Clientes;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Consultas;

internal sealed class ConsultaDeClientes(PedidosDbContext contexto) : IConsultaDeClientes
{
    public Task<Pagina<ClienteCadastrado>> ListarAsync(
        FiltroPorNome filtro,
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

        return clientes
            .OrderBy(cliente => ((string)(object)cliente.Nome).ToLower())
            .ThenBy(cliente => cliente.Id)
            .Select(cliente => new ClienteCadastrado(cliente.Id, cliente.Nome, cliente.Email, cliente.CriadoEm))
            .PaginarAsync(paginacao, cancellationToken);
    }

    public Task<ClienteCadastrado?> ObterAsync(ClienteId id, CancellationToken cancellationToken) =>
        contexto.Clientes.AsNoTracking()
            .Where(cliente => cliente.Id == id)
            .Select(cliente => new ClienteCadastrado(cliente.Id, cliente.Nome, cliente.Email, cliente.CriadoEm))
            .FirstOrDefaultAsync(cancellationToken);
}
