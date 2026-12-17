using System.Text.Json;
using Pedidos.Domain.Comum;
using static Pedidos.Application.Analises.Ferramentas.CamposDeArgumento;

namespace Pedidos.Application.Analises.Ferramentas;

public sealed class SomaDoValor(IConsultaDeAnalises consulta, CalendarioDeAnalise calendario) : IFerramentaDeAnalise
{
    public const string Nome = "somar_valor_pedidos";

    // Somar zero com duas casas deixa o total sempre com duas casas, também quando não há pedido.
    private const decimal ZeroComDuasCasas = 0.00m;

    public DefinicaoDeFerramenta Definicao { get; } = new(
        Nome,
        "Soma o valor dos pedidos da conta criados no período, de todos os status ou de um só. Devolve o total e o total formatado em reais.",
        Esquema([Periodo], [CampoDeStatus("Somar só os pedidos neste status. Sem status, soma todos."), .. CamposDoPeriodo()]));

    public async Task<Resultado<object>> ExecutarAsync(JsonElement argumentos, CancellationToken cancellationToken)
    {
        var leitor = new LeitorDeArgumentos(argumentos, Definicao);
        var status = leitor.Opcao(Status, StatusDosPedidos);
        var intervalo = leitor.Periodo(calendario);
        if (leitor.Erro is { } erro)
        {
            return erro;
        }

        var total = await consulta.SomarValorAsync(status, intervalo, cancellationToken) + ZeroComDuasCasas;

        return Resultado.Ok<object>(new { total, total_formatado = FormatoPtBr.Moeda(total) });
    }
}
