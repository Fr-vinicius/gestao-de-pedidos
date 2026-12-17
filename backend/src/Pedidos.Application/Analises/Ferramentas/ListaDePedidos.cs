using System.Text.Json;
using Pedidos.Domain.Comum;
using static Pedidos.Application.Analises.Ferramentas.CamposDeArgumento;

namespace Pedidos.Application.Analises.Ferramentas;

public sealed class ListaDePedidos(IConsultaDeAnalises consulta, CalendarioDeAnalise calendario) : IFerramentaDeAnalise
{
    public const string Nome = "listar_pedidos";
    public const int LimitePadrao = 10;
    public const int LimiteMaximo = 20;

    public DefinicaoDeFerramenta Definicao { get; } = new(
        Nome,
        $"Lista os pedidos da conta criados no período, resumidos, até {LimiteMaximo}. Serve para citar pedidos; para contar ou somar, usar as outras ferramentas.",
        Esquema(
            [Periodo],
            [CampoDeStatus("Listar só os pedidos neste status. Sem status, lista todos."), .. CamposDoPeriodo(), CampoDeOrdem(), CampoDeLimite(LimitePadrao, LimiteMaximo)]));

    public async Task<Resultado<object>> ExecutarAsync(JsonElement argumentos, CancellationToken cancellationToken)
    {
        var leitor = new LeitorDeArgumentos(argumentos, Definicao);
        var status = leitor.Opcao(Status, StatusDosPedidos);
        var intervalo = leitor.Periodo(calendario);
        var ordem = leitor.Opcao(Ordem, Ordens) ?? OrdemDaLista.MaisRecentes;
        var limite = leitor.Inteiro(Limite, LimitePadrao, minimo: 1, LimiteMaximo);
        if (leitor.Erro is { } erro)
        {
            return erro;
        }

        var pedidos = await consulta.ListarAsync(status, intervalo, ordem, limite, cancellationToken);

        return Resultado.Ok<object>(new
        {
            pedidos = pedidos.Select(pedido => new
            {
                id = pedido.Id.Valor,
                cliente = pedido.Cliente,
                produto = pedido.Produto,
                valor = pedido.Valor,
                valor_formatado = FormatoPtBr.Moeda(pedido.Valor),
                status = pedido.Status.ToString(),
                criado_em = FormatoPtBr.DataEHora(pedido.DataCriacao),
            }),
        });
    }
}
