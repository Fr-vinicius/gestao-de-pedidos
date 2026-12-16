using System.Text.Json;
using Pedidos.Api;
using Pedidos.Api.Endpoints;
using Pedidos.Api.Middlewares;
using Pedidos.Infrastructure;

if (VerificacaoDeSaude.FoiSolicitada(args))
{
    return await VerificacaoDeSaude.ExecutarAsync();
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfraestrutura(builder.Configuration);

builder.Services.AddTratamentoDeErros();
builder.Services.AddAutenticacao();
builder.Services.AddLimitesDeRequisicao();

builder.Services.ConfigureHttpJsonOptions(json =>
    json.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);
builder.Services.AddValidation();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseTratamentoDeErros();
app.UseAuthentication();
// Depois da autenticação, para o limite geral saber quem é o usuário, e antes da autorização, para valer também para quem não tem sessão.
app.UseRateLimiter();
app.UseAuthorization();

// O contrato não traz dado de ninguém, e o frontend gera os tipos a partir dele sem sessão.
app.MapOpenApi().AllowAnonymous();
app.MapSaude();
app.MapIdentidade();

await app.RunAsync();

return 0;

public partial class Program;
