using Pedidos.Application.Analises;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Tests.Analises.Suporte;

/// <summary>
/// As leituras das ferramentas, em memória. Guarda o que cada ferramenta pediu (status, intervalo,
/// ordem, limite), que é o que os testes da aplicação conferem; o isolamento por conta é do banco, e é
/// provado na integração.
/// </summary>
internal sealed class ConsultaDeAnalisesFalsa : IConsultaDeAnalises
{
    public int Quantidade { get; set; } = 12;

    public decimal Total { get; set; } = 2874.3m;

    public TempoDeAprovacao Aprovacao { get; set; } = new(252, 4);

    public StatusDoPedido? StatusPedido { get; private set; }

    public Intervalo? IntervaloPedido { get; private set; }

    public OrdemDaLista? OrdemPedida { get; private set; }

    public int? LimitePedido { get; private set; }

    public CriterioDoRanking? CriterioPedido { get; private set; }

    /// <summary>Quantas leituras rodaram, para provar que uma consulta repetida não vai ao banco.</summary>
    public int Leituras { get; private set; }

    public Task<int> ContarAsync(StatusDoPedido? status, Intervalo intervalo, CancellationToken cancellationToken)
    {
        Guardar(status, intervalo);
        return Task.FromResult(Quantidade);
    }

    public Task<decimal> SomarValorAsync(StatusDoPedido? status, Intervalo intervalo, CancellationToken cancellationToken)
    {
        Guardar(status, intervalo);
        return Task.FromResult(Total);
    }

    public Task<TempoDeAprovacao> MedirAprovacaoAsync(Intervalo intervalo, CancellationToken cancellationToken)
    {
        Guardar(null, intervalo);
        return Task.FromResult(Aprovacao);
    }

    public Task<IReadOnlyList<PedidoAnalisado>> ListarAsync(
        StatusDoPedido? status,
        Intervalo intervalo,
        OrdemDaLista ordem,
        int limite,
        CancellationToken cancellationToken)
    {
        Guardar(status, intervalo);
        OrdemPedida = ordem;
        LimitePedido = limite;

        IReadOnlyList<PedidoAnalisado> pedidos =
        [
            new(
                new PedidoId(Guid.Parse("0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90")),
                "Maria Souza",
                "Curso de Excel",
                249.90m,
                StatusDoPedido.Finalizado,
                new DateTimeOffset(2026, 12, 17, 14, 32, 5, TimeSpan.Zero)),
        ];
        return Task.FromResult(pedidos);
    }

    public Task<IReadOnlyList<PosicaoNoRanking>> RankingDeProdutosAsync(
        Intervalo intervalo,
        CriterioDoRanking criterio,
        int limite,
        CancellationToken cancellationToken) =>
        Ranking(intervalo, criterio, limite, "Curso de Excel");

    public Task<IReadOnlyList<PosicaoNoRanking>> RankingDeClientesAsync(
        Intervalo intervalo,
        CriterioDoRanking criterio,
        int limite,
        CancellationToken cancellationToken) =>
        Ranking(intervalo, criterio, limite, "Maria Souza");

    private Task<IReadOnlyList<PosicaoNoRanking>> Ranking(Intervalo intervalo, CriterioDoRanking criterio, int limite, string nome)
    {
        Guardar(null, intervalo);
        CriterioPedido = criterio;
        LimitePedido = limite;

        IReadOnlyList<PosicaoNoRanking> posicoes = [new(nome, 3, 749.70m)];
        return Task.FromResult(posicoes);
    }

    private void Guardar(StatusDoPedido? status, Intervalo intervalo)
    {
        Leituras++;
        StatusPedido = status;
        IntervaloPedido = intervalo;
    }
}
