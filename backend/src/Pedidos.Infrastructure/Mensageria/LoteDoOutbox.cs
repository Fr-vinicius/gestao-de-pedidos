using Npgsql;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// Até um lote de mensagens pendentes, presas a uma transação com o usuário do publicador. As linhas
/// ficam travadas até o fim: outra instância do publicador pula essas linhas, em vez de publicar as mesmas.
/// </summary>
internal sealed class LoteDoOutbox : IAsyncDisposable
{
    // O tamanho de ultimo_erro é limitado aqui para um erro longo não inchar a linha.
    private const int TamanhoMaximoDoErro = 500;

    private readonly NpgsqlConnection _conexao;
    private readonly NpgsqlTransaction _transacao;

    private LoteDoOutbox(NpgsqlConnection conexao, NpgsqlTransaction transacao, long pendentes, IReadOnlyList<LinhaDoOutbox> linhas)
    {
        _conexao = conexao;
        _transacao = transacao;
        Pendentes = pendentes;
        Linhas = linhas;
    }

    /// <summary>Todas as mensagens sem publicar no começo do ciclo, inclusive as que outra instância travou.</summary>
    public long Pendentes { get; }

    public IReadOnlyList<LinhaDoOutbox> Linhas { get; }

    public static async Task<LoteDoOutbox> ReservarAsync(
        NpgsqlDataSource banco,
        int tamanho,
        CancellationToken cancellationToken)
    {
        var conexao = await banco.OpenConnectionAsync(cancellationToken);
        var transacao = await conexao.BeginTransactionAsync(cancellationToken);

        // A contagem usa o mesmo índice parcial da leitura do lote (enviada_em nula).
        long pendentes;
        await using (var contagem = new NpgsqlCommand(
            "select count(*) from plataforma.outbox_mensagens where enviada_em is null",
            conexao,
            transacao))
        {
            pendentes = await contagem.ExecuteScalarAsync(cancellationToken) is long total ? total : 0;
        }

        await using var comando = new NpgsqlCommand(
            """
            select id, conta_id, tipo, versao, payload::text, correlation_id, traceparent
            from plataforma.outbox_mensagens
            where enviada_em is null
            order by criada_em
            limit @tamanho
            for update skip locked
            """,
            conexao,
            transacao);
        comando.Parameters.AddWithValue("tamanho", tamanho);

        var linhas = new List<LinhaDoOutbox>();
        await using (var leitor = await comando.ExecuteReaderAsync(cancellationToken))
        {
            while (await leitor.ReadAsync(cancellationToken))
            {
                linhas.Add(new LinhaDoOutbox(
                    leitor.GetGuid(0),
                    leitor.GetGuid(1),
                    leitor.GetString(2),
                    leitor.GetInt32(3),
                    leitor.GetString(4),
                    leitor.GetGuid(5),
                    leitor.IsDBNull(6) ? null : leitor.GetString(6)));
            }
        }

        return new LoteDoOutbox(conexao, transacao, pendentes, linhas);
    }

    public Task MarcarEnviadaAsync(Guid id, DateTimeOffset agora, CancellationToken cancellationToken) =>
        ExecutarAsync(
            "update plataforma.outbox_mensagens set enviada_em = @agora where id = @id",
            cancellationToken,
            ("id", id),
            ("agora", agora));

    public Task RegistrarFalhaAsync(Guid id, Exception erro, CancellationToken cancellationToken) =>
        ExecutarAsync(
            "update plataforma.outbox_mensagens set tentativas = tentativas + 1, ultimo_erro = @erro where id = @id",
            cancellationToken,
            ("id", id),
            ("erro", Resumir(erro)));

    public Task ConfirmarAsync(CancellationToken cancellationToken) => _transacao.CommitAsync(cancellationToken);

    public async ValueTask DisposeAsync()
    {
        await _transacao.DisposeAsync();
        await _conexao.DisposeAsync();
    }

    // O tipo e a mensagem do erro do broker: dizem o que houve sem levar o corpo nem a credencial.
    private static string Resumir(Exception erro)
    {
        var texto = $"{erro.GetType().Name}: {erro.Message}";
        return texto.Length <= TamanhoMaximoDoErro ? texto : texto[..TamanhoMaximoDoErro];
    }

    private async Task ExecutarAsync(
        string sql,
        CancellationToken cancellationToken,
        params (string Nome, object Valor)[] parametros)
    {
        await using var comando = new NpgsqlCommand(sql, _conexao, _transacao);
        foreach (var (nome, valor) in parametros)
        {
            comando.Parameters.AddWithValue(nome, valor);
        }

        await comando.ExecuteNonQueryAsync(cancellationToken);
    }
}
