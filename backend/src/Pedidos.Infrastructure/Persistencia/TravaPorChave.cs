using Microsoft.EntityFrameworkCore;

namespace Pedidos.Infrastructure.Persistencia;

/// <summary>
/// Fila por chave, para os repositórios: quem pede a mesma chave roda um depois do outro. É uma trava
/// consultiva do Postgres presa à transação, que o banco solta sozinho no commit ou no rollback, então
/// não existe trava esquecida. Custa uma transação aberta enquanto o caso de uso roda.
/// </summary>
internal sealed class TravaPorChave(PedidosDbContext contexto, TransacaoAtual transacao)
{
    /// <summary>Espera a vez. Quem chega depois só passa quando a transação de quem chegou antes termina.</summary>
    public async Task SegurarAsync(string chave, CancellationToken cancellationToken)
    {
        await transacao.AbrirAsync(cancellationToken);

        // A trava pede um número. Duas chaves com o mesmo hash só esperam uma pela outra sem necessidade.
        await contexto.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({chave}, 0))",
            cancellationToken);
    }

    /// <summary>Não espera: devolve falso quando outra transação está com a trava.</summary>
    public async Task<bool> TentarAsync(string chave, CancellationToken cancellationToken)
    {
        await transacao.AbrirAsync(cancellationToken);

        return await contexto.Database
            .SqlQuery<bool>($"SELECT pg_try_advisory_xact_lock(hashtextextended({chave}, 0)) AS \"Value\"")
            .SingleAsync(cancellationToken);
    }
}
