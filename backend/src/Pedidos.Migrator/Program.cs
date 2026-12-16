using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Pedidos.Infrastructure.Persistencia;
using Pedidos.Migrator;

// Aplica as migrations com o usuário dono das tabelas, cria as contas de demonstração e os dados delas
// quando o seed está ligado, e termina. A API e o worker só sobem depois que este processo termina com código 0.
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

    var contasCriadas = await ContasDeDemonstracao.CriarAsync(contexto, configuracao, TimeProvider.System);
    if (contasCriadas.Falhou)
    {
        // E-mail ou senha de demonstração fora da regra: melhor parar a subida do que deixar o ambiente sem as contas.
        Console.Error.WriteLine($"Contas de demonstração não criadas: {contasCriadas.Erro.Mensagem}");
        return 1;
    }

    Console.WriteLine($"Contas de demonstração criadas: {contasCriadas.Valor}.");

    var pedidosCriados = await DadosDeDemonstracao.CriarAsync(connectionString, configuracao, TimeProvider.System);
    if (pedidosCriados.Falhou)
    {
        Console.Error.WriteLine($"Dados de demonstração não criados: {pedidosCriados.Erro.Mensagem}");
        return 1;
    }

    Console.WriteLine($"Pedidos de demonstração criados: {pedidosCriados.Valor}.");
    return 0;
}
catch (Exception erro)
{
    // Qualquer falha derruba a subida do ambiente: melhor parar aqui do que subir a API sobre um banco pela metade.
    Console.Error.WriteLine($"Falha ao preparar o banco: {erro}");
    return 1;
}
