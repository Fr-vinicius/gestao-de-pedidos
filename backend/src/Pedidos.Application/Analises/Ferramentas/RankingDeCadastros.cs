using System.Text.Json;
using Pedidos.Domain.Comum;
using static Pedidos.Application.Analises.Ferramentas.CamposDeArgumento;

namespace Pedidos.Application.Analises.Ferramentas;

/// <summary>
/// Os produtos ou os clientes com mais pedidos, ou com mais valor, no período. As duas ferramentas só
/// diferem no nome, no texto e na consulta, então são a mesma classe.
/// </summary>
public sealed class RankingDeCadastros(
    string nome,
    string itens,
    Func<Intervalo, CriterioDoRanking, int, CancellationToken, Task<IReadOnlyList<PosicaoNoRanking>>> consultar,
    CalendarioDeAnalise calendario) : IFerramentaDeAnalise
{
    public const string Produtos = "ranking_produtos";
    public const string Clientes = "ranking_clientes";
    public const int LimitePadrao = 5;
    public const int LimiteMaximo = 10;

    public DefinicaoDeFerramenta Definicao { get; } = new(
        nome,
        $"Os {itens} com mais pedidos ou com mais valor somado no período, até {LimiteMaximo}, com a quantidade e o valor de cada um.",
        Esquema([Periodo, Criterio], [.. CamposDoPeriodo(), CampoDeCriterio(), CampoDeLimite(LimitePadrao, LimiteMaximo)]));

    public static RankingDeCadastros DeProdutos(IConsultaDeAnalises consulta, CalendarioDeAnalise calendario) =>
        new(Produtos, "produtos", consulta.RankingDeProdutosAsync, calendario);

    public static RankingDeCadastros DeClientes(IConsultaDeAnalises consulta, CalendarioDeAnalise calendario) =>
        new(Clientes, "clientes", consulta.RankingDeClientesAsync, calendario);

    public async Task<Resultado<object>> ExecutarAsync(JsonElement argumentos, CancellationToken cancellationToken)
    {
        var leitor = new LeitorDeArgumentos(argumentos, Definicao);
        var intervalo = leitor.Periodo(calendario);
        var criterio = leitor.Opcao(Criterio, Criterios, obrigatorio: true);
        var limite = leitor.Inteiro(Limite, LimitePadrao, minimo: 1, LimiteMaximo);
        if (leitor.Erro is not null || criterio is not { } escolhido)
        {
            return leitor.Erro ?? ErrosDeArgumento.CampoObrigatorio(Criterio, [.. Criterios.Keys]);
        }

        var posicoes = await consultar(intervalo, escolhido, limite, cancellationToken);

        return Resultado.Ok<object>(new Dictionary<string, object>
        {
            [itens] = posicoes.Select(posicao => new
            {
                nome = posicao.Nome,
                quantidade = posicao.Quantidade,
                valor = posicao.Valor,
                valor_formatado = FormatoPtBr.Moeda(posicao.Valor),
            }),
        });
    }
}
