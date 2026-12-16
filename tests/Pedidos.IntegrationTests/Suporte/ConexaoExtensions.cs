using Npgsql;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>SQL direto nos testes, para conferir o banco sem passar pelo que está sendo testado.</summary>
internal static class ConexaoExtensions
{
    public static async Task<int> ExecutarAsync(
        this NpgsqlConnection conexao,
        string sql,
        params (string Nome, object Valor)[] parametros)
    {
        await using var comando = CriarComando(conexao, sql, parametros);
        return await comando.ExecuteNonQueryAsync();
    }

    public static async Task<List<T>> ListarAsync<T>(
        this NpgsqlConnection conexao,
        string sql,
        params (string Nome, object Valor)[] parametros)
    {
        await using var comando = CriarComando(conexao, sql, parametros);
        await using var leitor = await comando.ExecuteReaderAsync();

        var valores = new List<T>();
        while (await leitor.ReadAsync())
        {
            valores.Add(leitor.GetFieldValue<T>(0));
        }

        return valores;
    }

    public static async Task<T> UmAsync<T>(
        this NpgsqlConnection conexao,
        string sql,
        params (string Nome, object Valor)[] parametros) =>
        (await conexao.ListarAsync<T>(sql, parametros)).Single();

    private static NpgsqlCommand CriarComando(NpgsqlConnection conexao, string sql, (string Nome, object Valor)[] parametros)
    {
        var comando = new NpgsqlCommand(sql, conexao);
        foreach (var (nome, valor) in parametros)
        {
            comando.Parameters.AddWithValue(nome, valor);
        }

        return comando;
    }
}
