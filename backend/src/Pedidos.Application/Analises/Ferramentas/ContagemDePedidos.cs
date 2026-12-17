using System.Text.Json;
using Pedidos.Domain.Comum;
using static Pedidos.Application.Analises.Ferramentas.CamposDeArgumento;

namespace Pedidos.Application.Analises.Ferramentas;

public sealed class ContagemDePedidos(IConsultaDeAnalises consulta, CalendarioDeAnalise calendario) : IFerramentaDeAnalise
{
    public const string Nome = "contar_pedidos";

    public DefinicaoDeFerramenta Definicao { get; } = new(
        Nome,
        "Conta os pedidos da conta criados no período, de todos os status ou de um só.",
        Esquema([Periodo], [CampoDeStatus("Contar só os pedidos neste status. Sem status, conta todos."), .. CamposDoPeriodo()]));

    public async Task<Resultado<object>> ExecutarAsync(JsonElement argumentos, CancellationToken cancellationToken)
    {
        var leitor = new LeitorDeArgumentos(argumentos, Definicao);
        var status = leitor.Opcao(Status, StatusDosPedidos);
        var intervalo = leitor.Periodo(calendario);
        if (leitor.Erro is { } erro)
        {
            return erro;
        }

        var quantidade = await consulta.ContarAsync(status, intervalo, cancellationToken);

        return Resultado.Ok<object>(new { quantidade });
    }
}
