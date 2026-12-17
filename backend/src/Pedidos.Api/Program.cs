using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Pedidos.Api;
using Pedidos.Api.Endpoints;
using Pedidos.Api.Endpoints.Formato;
using Pedidos.Api.Middlewares;
using Pedidos.Api.TempoReal;
using Pedidos.Infrastructure;
using Pedidos.Infrastructure.Observabilidade;

if (VerificacaoDeSaude.FoiSolicitada(args))
{
    return await VerificacaoDeSaude.ExecutarAsync();
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfraestrutura(builder.Configuration);
builder.Services.AddObservabilidade(builder.Configuration)
    // O compose consulta a prontidão a cada 10 segundos: sem o filtro, cada consulta seria um trace no painel.
    .WithTracing(rastreio => rastreio.AddAspNetCoreInstrumentation(opcoes => opcoes.Filter = http =>
        http.Request.Path != SaudeEndpoints.RotaDeVida && http.Request.Path != SaudeEndpoints.RotaDeProntidao))
    .WithMetrics(metricas => metricas.AddAspNetCoreInstrumentation());

builder.Services.AddTratamentoDeErros();
builder.Services.AddAutenticacao();
builder.Services.AddLimitesDeRequisicao();
builder.Services.AddTempoReal();

builder.Services.AddFormatoDoJson();
builder.Services.AddValidation();
builder.Services.AddOpenApi(contrato => contrato.AddOperationTransformer<ChaveDeIdempotenciaNoContrato>());
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseRespostasSemCache(IdentidadeEndpoints.Rota);
app.UseTratamentoDeErros();
app.UseAuthentication();
app.UseContaNaTelemetria();
// Depois da autenticação, para o limite geral saber quem é o usuário, e antes da autorização, para valer também para quem não tem sessão.
app.UseRateLimiter();
app.UseAuthorization();

// O contrato não traz dado de ninguém, e o frontend gera os tipos a partir dele sem sessão.
app.MapOpenApi().AllowAnonymous();
app.MapSaude();
app.MapIdentidade();
app.MapClientes();
app.MapProdutos();
app.MapPedidos();
app.MapAnalises();

await app.RunAsync();

return 0;

public partial class Program;
