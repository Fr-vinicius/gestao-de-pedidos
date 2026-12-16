using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Pedidos.Application.Comum;

namespace Pedidos.Infrastructure.Persistencia.Interceptors;

/// <summary>
/// Diz ao banco qual é a conta da sessão, toda vez que uma conexão é aberta. As políticas de Row Level
/// Security leem esse valor. Sem conta, o valor fica vazio e nenhuma linha de negócio aparece.
/// </summary>
/// <remarks>
/// O valor vale para a sessão do banco, e não para a transação, porque o EF Core abre a conexão antes
/// de começar a transação. Quem o apaga é o pool do Npgsql, que limpa o estado da sessão ao receber a
/// conexão de volta. Por isso a connection string não pode usar "No Reset On Close".
/// </remarks>
public sealed class ContaNaConexaoInterceptor(IContaAtual contaAtual) : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var comando = CriarComando(connection);
        comando.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await using var comando = CriarComando(connection);
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }

    private DbCommand CriarComando(DbConnection conexao)
    {
        var comando = conexao.CreateCommand();
        comando.CommandText = "select set_config('app.conta_id', @conta, false)";

        var conta = comando.CreateParameter();
        conta.ParameterName = "conta";
        conta.Value = contaAtual.ContaId?.ToString() ?? string.Empty;
        comando.Parameters.Add(conta);

        return comando;
    }
}
