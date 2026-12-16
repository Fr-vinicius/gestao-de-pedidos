using System.Reflection;
using NetArchTest.Rules;
using Shouldly;

namespace Pedidos.ArchitectureTests;

public sealed class RegrasDeDependenciaTests
{
    private static readonly Assembly Dominio = typeof(Domain.ReferenciaDoAssembly).Assembly;
    private static readonly Assembly Aplicacao = typeof(Application.ReferenciaDoAssembly).Assembly;

    private static readonly string NamespaceDaAplicacao = NamespaceDe(typeof(Application.ReferenciaDoAssembly));
    private static readonly string NamespaceDaInfraestrutura = NamespaceDe(typeof(Infrastructure.ReferenciaDoAssembly));
    private static readonly string NamespaceDaApi = NamespaceDe(typeof(Api.ReferenciaDoAssembly));
    private static readonly string NamespaceDoWorker = NamespaceDe(typeof(Worker.ReferenciaDoAssembly));

    [Fact]
    public void Dominio_nao_depende_de_aplicacao() =>
        NaoDependeDe(Dominio, NamespaceDaAplicacao);

    [Fact]
    public void Dominio_nao_depende_de_infraestrutura() =>
        NaoDependeDe(Dominio, NamespaceDaInfraestrutura);

    [Fact]
    public void Dominio_nao_depende_de_api_nem_de_worker() =>
        NaoDependeDe(Dominio, NamespaceDaApi, NamespaceDoWorker);

    [Fact]
    public void Dominio_nao_depende_de_bibliotecas_de_infraestrutura() =>
        NaoDependeDe(Dominio, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "RabbitMQ", "Npgsql");

    [Fact]
    public void Aplicacao_nao_depende_de_infraestrutura() =>
        NaoDependeDe(Aplicacao, NamespaceDaInfraestrutura);

    [Fact]
    public void Aplicacao_nao_depende_de_api_nem_de_worker() =>
        NaoDependeDe(Aplicacao, NamespaceDaApi, NamespaceDoWorker);

    [Fact]
    public void Aplicacao_nao_depende_de_bibliotecas_de_infraestrutura() =>
        NaoDependeDe(Aplicacao, "Microsoft.EntityFrameworkCore", "RabbitMQ", "Npgsql");

    private static void NaoDependeDe(Assembly assembly, params string[] namespacesProibidos)
    {
        var resultado = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(namespacesProibidos)
            .GetResult();

        var tiposInfratores = resultado.FailingTypeNames ?? [];

        tiposInfratores.ShouldBeEmpty(
            $"{assembly.GetName().Name} não pode depender de: {string.Join(", ", namespacesProibidos)}");
    }

    private static string NamespaceDe(Type ancora) =>
        ancora.Namespace ?? throw new InvalidOperationException($"{ancora.Name} está sem namespace.");
}
