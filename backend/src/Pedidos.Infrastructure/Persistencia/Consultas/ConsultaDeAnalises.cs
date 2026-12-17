using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Analises;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Infrastructure.Persistencia.Consultas;

/// <summary>
/// As leituras das ferramentas de perguntas. Passam pelo mesmo contexto das outras consultas, e por isso
/// pelo filtro de conta e pelo RLS: a ferramenta não tem como pedir outra conta.
/// </summary>
internal sealed class ConsultaDeAnalises(PedidosDbContext contexto) : IConsultaDeAnalises
{
    public Task<int> ContarAsync(StatusDoPedido? status, Intervalo intervalo, CancellationToken cancellationToken) =>
        Pedidos(status, intervalo).CountAsync(cancellationToken);

    // O valor é objeto de valor: a conversão para decimal é o que deixa o banco somar a coluna.
    public Task<decimal> SomarValorAsync(StatusDoPedido? status, Intervalo intervalo, CancellationToken cancellationToken) =>
        Pedidos(status, intervalo).SumAsync(pedido => (decimal)(object)pedido.Valor, cancellationToken);

    public async Task<TempoDeAprovacao> MedirAprovacaoAsync(Intervalo intervalo, CancellationToken cancellationToken)
    {
        var finalizados = Pedidos(StatusDoPedido.Finalizado, intervalo);

        // Média nula quando não há pedido: a média de nada não é zero.
        var media = await finalizados
            .Select(pedido => (double?)(
                pedido.Historico.Where(linha => linha.StatusNovo == StatusDoPedido.Finalizado).Min(linha => linha.OcorridoEm)
                - pedido.Historico.Where(linha => linha.StatusNovo == StatusDoPedido.Pendente).Min(linha => linha.OcorridoEm)).TotalSeconds)
            .AverageAsync(cancellationToken);

        return new TempoDeAprovacao(media, await finalizados.CountAsync(cancellationToken));
    }

    public async Task<IReadOnlyList<PedidoAnalisado>> ListarAsync(
        StatusDoPedido? status,
        Intervalo intervalo,
        OrdemDaLista ordem,
        int limite,
        CancellationToken cancellationToken)
    {
        var pedidos = Pedidos(status, intervalo);

        // O id desempata na mesma direção: é um UUID v7, na ordem de criação.
        var ordenados = ordem switch
        {
            OrdemDaLista.MaisAntigos => pedidos.OrderBy(pedido => pedido.DataCriacao).ThenBy(pedido => pedido.Id),
            OrdemDaLista.MaiorValor => pedidos.OrderByDescending(pedido => pedido.Valor).ThenByDescending(pedido => pedido.Id),
            OrdemDaLista.MenorValor => pedidos.OrderBy(pedido => pedido.Valor).ThenBy(pedido => pedido.Id),
            _ => pedidos.OrderByDescending(pedido => pedido.DataCriacao).ThenByDescending(pedido => pedido.Id),
        };

        return await ordenados
            .Take(limite)
            .Select(pedido => new PedidoAnalisado(
                pedido.Id,
                (string)(object)pedido.Cliente.Nome,
                (string)(object)pedido.Produto.Nome,
                (decimal)(object)pedido.Valor,
                pedido.Status,
                pedido.DataCriacao))
            .ToListAsync(cancellationToken);
    }

    public Task<IReadOnlyList<PosicaoNoRanking>> RankingDeProdutosAsync(
        Intervalo intervalo,
        CriterioDoRanking criterio,
        int limite,
        CancellationToken cancellationToken) =>
        RankingAsync(
            Pedidos(null, intervalo).Select(pedido => new Venda
            {
                CadastroId = (Guid)(object)pedido.Produto.Id,
                Nome = (string)(object)pedido.Produto.Nome,
                Valor = (decimal)(object)pedido.Valor,
            }),
            criterio,
            limite,
            cancellationToken);

    public Task<IReadOnlyList<PosicaoNoRanking>> RankingDeClientesAsync(
        Intervalo intervalo,
        CriterioDoRanking criterio,
        int limite,
        CancellationToken cancellationToken) =>
        RankingAsync(
            Pedidos(null, intervalo).Select(pedido => new Venda
            {
                CadastroId = (Guid)(object)pedido.Cliente.Id,
                Nome = (string)(object)pedido.Cliente.Nome,
                Valor = (decimal)(object)pedido.Valor,
            }),
            criterio,
            limite,
            cancellationToken);

    private IQueryable<Pedido> Pedidos(StatusDoPedido? status, Intervalo intervalo)
    {
        var pedidos = contexto.Pedidos.AsNoTracking();

        if (status is { } filtro)
        {
            pedidos = pedidos.Where(pedido => pedido.Status == filtro);
        }

        if (intervalo.Inicio is { } inicio)
        {
            pedidos = pedidos.Where(pedido => pedido.DataCriacao >= inicio);
        }

        if (intervalo.Fim is { } fim)
        {
            pedidos = pedidos.Where(pedido => pedido.DataCriacao < fim);
        }

        return pedidos;
    }

    // Agrupa pelo cadastro, e não pelo nome: homônimos são cadastros diferentes. O nome exibido é o
    // guardado nos pedidos, e o empate se resolve pelo nome.
    private static async Task<IReadOnlyList<PosicaoNoRanking>> RankingAsync(
        IQueryable<Venda> vendas,
        CriterioDoRanking criterio,
        int limite,
        CancellationToken cancellationToken)
    {
        var posicoes = vendas
            .GroupBy(venda => venda.CadastroId)
            .Select(grupo => new Posicao
            {
                Nome = grupo.Max(venda => venda.Nome) ?? string.Empty,
                Quantidade = grupo.Count(),
                Valor = grupo.Sum(venda => venda.Valor),
            });

        var ordenadas = criterio == CriterioDoRanking.Valor
            ? posicoes.OrderByDescending(posicao => posicao.Valor).ThenByDescending(posicao => posicao.Quantidade)
            : posicoes.OrderByDescending(posicao => posicao.Quantidade).ThenByDescending(posicao => posicao.Valor);

        var lidas = await ordenadas.ThenBy(posicao => posicao.Nome).Take(limite).ToListAsync(cancellationToken);

        return [.. lidas.Select(posicao => new PosicaoNoRanking(posicao.Nome, posicao.Quantidade, posicao.Valor))];
    }

    // Classes com propriedades, e não records: o EF Core só compõe agrupamento e ordem sobre projeção por inicializador.
    private sealed class Venda
    {
        public Guid CadastroId { get; init; }

        public string Nome { get; init; } = string.Empty;

        public decimal Valor { get; init; }
    }

    private sealed class Posicao
    {
        public string Nome { get; init; } = string.Empty;

        public int Quantidade { get; init; }

        public decimal Valor { get; init; }
    }
}
