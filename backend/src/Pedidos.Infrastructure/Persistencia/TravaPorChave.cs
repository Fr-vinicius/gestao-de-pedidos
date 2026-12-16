using Microsoft.EntityFrameworkCore;

namespace Pedidos.Infrastructure.Persistencia;

/// <summary>
/// Fila por chave, para os repositórios: quem pede a mesma chave roda um depois do outro. É uma trava
/// consultiva do Postgres presa à transação, que o banco solta sozinho no commit ou no rollback, então
/// não existe trava esquecida. Custa uma transação aberta enquanto o caso de uso roda.
/// </summary>
internal sealed class TravaPorChave(PedidosDbContext contexto)
{
    public async Task SegurarAsync(string chave, CancellationToken cancellationToken)
    {
        // A transação é confirmada pela unidade de trabalho. Sem gravação, ela é desfeita quando a requisição termina.
        if (contexto.Database.CurrentTransaction is null)
        {
            await contexto.Database.BeginTransactionAsync(cancellationToken);
        }

        // A trava pede um número. Duas chaves com o mesmo hash só esperam uma pela outra sem necessidade.
        await contexto.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({chave}, 0))",
            cancellationToken);
    }
}
