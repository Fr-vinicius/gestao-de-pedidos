using Pedidos.Worker;

if (VerificacaoDeSaude.FoiSolicitada(args))
{
    return VerificacaoDeSaude.Executar(ArquivoDeBatimento.Padrao, TimeProvider.System);
}

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWorker(builder.Configuration, ArquivoDeBatimento.Padrao);

var host = builder.Build();

await host.RunAsync();

return 0;
