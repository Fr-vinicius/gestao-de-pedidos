using System.Text.Json;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Analises.Ferramentas;

/// <summary>
/// Uma ferramenta de leitura que o modelo pode pedir. Recebe só os argumentos do modelo: a conta vem da
/// sessão, pela consulta, e nunca é argumento. Argumento inválido volta como falha, nunca como exceção.
/// </summary>
public interface IFerramentaDeAnalise
{
    DefinicaoDeFerramenta Definicao { get; }

    /// <summary>O resultado, com os valores já formatados em pt-BR, para virar o JSON que volta ao modelo.</summary>
    Task<Resultado<object>> ExecutarAsync(JsonElement argumentos, CancellationToken cancellationToken);
}
