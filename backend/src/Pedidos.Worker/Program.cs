using Pedidos.Infrastructure.Observabilidade;
using Pedidos.Worker;

if (VerificacaoDeSaude.FoiSolicitada(args))
{
    return VerificacaoDeSaude.Executar(ArquivoDeBatimento.Padrao, TimeProvider.System);
}

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWorker(builder.Configuration, ArquivoDeBatimento.Padrao);
builder.Services.AddObservabilidade(builder.Configuration);

var host = builder.Build();

await host.RunAsync();

return 0;
