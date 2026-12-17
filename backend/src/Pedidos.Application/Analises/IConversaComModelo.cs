using Pedidos.Domain.Comum;

namespace Pedidos.Application.Analises;

/// <summary>
/// Uma conversa em andamento. Quem implementa guarda o que o modelo respondeu em cada volta e o devolve
/// inteiro na volta seguinte: o caso de uso só vê o que precisa para decidir o próximo passo.
/// </summary>
public interface IConversaComModelo
{
    /// <summary>
    /// Uma volta. A primeira leva a pergunta; cada uma das seguintes leva, numa mensagem só, os resultados
    /// de todas as ferramentas pedidas na volta anterior. O prazo é o que sobra do tempo da pergunta.
    /// </summary>
    Task<Resultado<VoltaDoModelo>> EnviarAsync(
        IReadOnlyList<ResultadoDeFerramenta> resultados,
        TimeSpan prazo,
        CancellationToken cancellationToken);
}
