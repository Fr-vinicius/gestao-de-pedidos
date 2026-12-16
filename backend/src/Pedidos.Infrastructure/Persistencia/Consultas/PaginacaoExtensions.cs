using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Comum;

namespace Pedidos.Infrastructure.Persistencia.Consultas;

internal static class PaginacaoExtensions
{
    /// <summary>
    /// Conta tudo o que a consulta encontra e traz só a página pedida. A consulta chega filtrada e
    /// ordenada: sem ordem fixa, um item pode aparecer em duas páginas ou em nenhuma.
    /// </summary>
    public static async Task<Pagina<T>> PaginarAsync<T>(
        this IQueryable<T> consulta,
        Paginacao paginacao,
        CancellationToken cancellationToken)
    {
        var total = await consulta.CountAsync(cancellationToken);
        var itens = await consulta.Skip(paginacao.Pular).Take(paginacao.Tamanho).ToListAsync(cancellationToken);

        return new Pagina<T>(itens, total, paginacao);
    }
}
