using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Analises;

/// <summary>
/// As leituras que as ferramentas de perguntas fazem nos pedidos da conta. Só leem: nenhuma passa pelo
/// agregado nem grava. A conta não é parâmetro, vem da sessão, como em toda consulta.
/// </summary>
public interface IConsultaDeAnalises
{
    Task<int> ContarAsync(StatusDoPedido? status, Intervalo intervalo, CancellationToken cancellationToken);

    Task<decimal> SomarValorAsync(StatusDoPedido? status, Intervalo intervalo, CancellationToken cancellationToken);

    /// <summary>O tempo entre o Pendente e o Finalizado, pelo histórico, dos pedidos criados no intervalo que já terminaram.</summary>
    Task<TempoDeAprovacao> MedirAprovacaoAsync(Intervalo intervalo, CancellationToken cancellationToken);

    Task<IReadOnlyList<PedidoAnalisado>> ListarAsync(
        StatusDoPedido? status,
        Intervalo intervalo,
        OrdemDaLista ordem,
        int limite,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PosicaoNoRanking>> RankingDeProdutosAsync(
        Intervalo intervalo,
        CriterioDoRanking criterio,
        int limite,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PosicaoNoRanking>> RankingDeClientesAsync(
        Intervalo intervalo,
        CriterioDoRanking criterio,
        int limite,
        CancellationToken cancellationToken);
}
