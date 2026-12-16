using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Pedidos.Infrastructure.Persistencia;

// Aplica as migrations com o usuário dono das tabelas e termina. A API e o worker só sobem depois
// que este processo termina com código 0.
var configuracao = new ConfigurationBuilder().AddEnvironmentVariables().Build();
var connectionString = configuracao.GetConnectionString("Owner");

if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("ConnectionStrings:Owner não foi definida.");
    return 1;
}

try
{
    await using var contexto = PedidosDbContextFactory.Criar(connectionString);

    var pendentes = (await contexto.Database.GetPendingMigrationsAsync()).ToList();
    await contexto.Database.MigrateAsync();

    Console.WriteLine(pendentes.Count == 0
        ? "Nenhuma migration para aplicar."
        : $"Migrations aplicadas: {string.Join(", ", pendentes)}.");
    return 0;
}
catch (Exception erro)
{
    // Qualquer falha derruba a subida do ambiente: melhor parar aqui do que subir a API sobre um banco pela metade.
    Console.Error.WriteLine($"Falha ao aplicar as migrations: {erro}");
    return 1;
}
