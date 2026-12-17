using System.Reflection;
using NetArchTest.Rules;
using Pedidos.Infrastructure.Persistencia;
using Shouldly;

namespace Pedidos.ArchitectureTests;

public sealed class RegrasDeDependenciaTests
{
    private static readonly Assembly Dominio = typeof(Domain.ReferenciaDoAssembly).Assembly;
    private static readonly Assembly Aplicacao = typeof(Application.ReferenciaDoAssembly).Assembly;
    private static readonly Assembly Api = typeof(Api.ReferenciaDoAssembly).Assembly;
    private static readonly Assembly Worker = typeof(Worker.ReferenciaDoAssembly).Assembly;

    private static readonly string NamespaceDaAplicacao = NamespaceDe(typeof(Application.ReferenciaDoAssembly));
    private static readonly string NamespaceDaInfraestrutura = NamespaceDe(typeof(Infrastructure.ReferenciaDoAssembly));
    private static readonly string NamespaceDaApi = NamespaceDe(typeof(Api.ReferenciaDoAssembly));
    private static readonly string NamespaceDoWorker = NamespaceDe(typeof(Worker.ReferenciaDoAssembly));
    private static readonly string NomeDoContextoDoBanco = typeof(PedidosDbContext).FullName
        ?? throw new InvalidOperationException("O contexto do banco está sem nome.");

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

    // A telemetria fica na infraestrutura. Domínio e aplicação usam só o que o próprio .NET traz (ActivitySource, Meter).
    [Fact]
    public void Dominio_e_aplicacao_nao_dependem_do_opentelemetry()
    {
        NaoDependeDe(Dominio, "OpenTelemetry");
        NaoDependeDe(Aplicacao, "OpenTelemetry");
    }

    // O provedor de IA fica atrás de IModeloDeLinguagem: só a infraestrutura conhece o SDK da Claude API.
    [Fact]
    public void Dominio_e_aplicacao_nao_dependem_do_sdk_da_ia()
    {
        NaoDependeDe(Dominio, "Anthropic");
        NaoDependeDe(Aplicacao, "Anthropic");
    }

    [Fact]
    public void Api_e_worker_nao_usam_o_sdk_da_ia()
    {
        NaoDependeDe(Api, "Anthropic");
        NaoDependeDe(Worker, "Anthropic");
    }

    // A API e o worker falam com o banco só pelos casos de uso. O contexto e o EF Core ficam atrás deles.
    [Fact]
    public void Api_nao_usa_o_contexto_do_banco_nem_o_entity_framework() =>
        NaoDependeDe(Api, NomeDoContextoDoBanco, "Microsoft.EntityFrameworkCore");

    [Fact]
    public void Worker_nao_usa_o_contexto_do_banco_nem_o_entity_framework() =>
        NaoDependeDe(Worker, NomeDoContextoDoBanco, "Microsoft.EntityFrameworkCore");

    // O broker fica atrás da infraestrutura: a API e o worker só registram a mensageria pela extensão dela.
    [Fact]
    public void Api_nao_usa_o_cliente_do_rabbitmq() =>
        NaoDependeDe(Api, "RabbitMQ");

    [Fact]
    public void Worker_nao_usa_o_cliente_do_rabbitmq() =>
        NaoDependeDe(Worker, "RabbitMQ");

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
