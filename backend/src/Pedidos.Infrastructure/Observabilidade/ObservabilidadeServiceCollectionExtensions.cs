using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Pedidos.Application.Comum;
using Pedidos.Application.Pedidos;
using Pedidos.Infrastructure.Mensageria;

namespace Pedidos.Infrastructure.Observabilidade;

public static class ObservabilidadeServiceCollectionExtensions
{
    // A mesma variável que o SDK do OpenTelemetry lê para saber para onde exportar.
    private const string EnderecoDoColetor = "OTEL_EXPORTER_OTLP_ENDPOINT";

    // Do .NET 9 em diante, o próprio runtime publica as métricas dele neste medidor, sem pacote.
    private const string MedidorDoRuntime = "System.Runtime";

    /// <summary>
    /// Traces, métricas e logs pelo OpenTelemetry, comuns à API e ao worker: os spans dos casos de uso,
    /// da mensageria, do Npgsql e do HttpClient; as métricas do runtime, dos pedidos e da mensageria; e
    /// os logs com o trace_id, o span_id e as propriedades do escopo (conta_id, pedido_id). A exportação
    /// é por OTLP, em lote e em segundo plano: com o coletor fora do ar a telemetria se perde, e nenhuma
    /// requisição cai nem espera por ele. Sem OTEL_EXPORTER_OTLP_ENDPOINT, nada é exportado. Quem chama
    /// acrescenta a instrumentação do próprio host.
    /// </summary>
    public static OpenTelemetryBuilder AddObservabilidade(this IServiceCollection services, IConfiguration configuracao)
    {
        var telemetria = services.AddOpenTelemetry()
            .WithTracing(rastreio => rastreio
                .AddSource(Rastreamento.Fonte, RastreamentoDaMensageria.Fonte, RastreamentoDoBanco.Fonte)
                .AddHttpClientInstrumentation())
            .WithMetrics(metricas => metricas
                .AddMeter(MetricasDePedidos.Medidor, MetricasDaMensageria.Medidor, MedidorDoRuntime))
            .WithLogging(configureBuilder: null, configureOptions: logs =>
            {
                logs.IncludeScopes = true;
                logs.IncludeFormattedMessage = true;
            });

        if (!string.IsNullOrWhiteSpace(configuracao[EnderecoDoColetor]))
        {
            telemetria.UseOtlpExporter();
        }

        return telemetria;
    }
}
