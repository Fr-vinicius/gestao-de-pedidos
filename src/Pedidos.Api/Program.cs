using Pedidos.Api;
using Pedidos.Api.Endpoints;

if (VerificacaoDeSaude.FoiSolicitada(args))
{
    return await VerificacaoDeSaude.ExecutarAsync();
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapSaude();

await app.RunAsync();

return 0;

public partial class Program;
