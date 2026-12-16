using System.Reflection;
using Microsoft.AspNetCore.Http;
using NetArchTest.Rules;
using Pedidos.Api.Endpoints;
using Pedidos.Api.Middlewares;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.ArchitectureTests;

/// <summary>
/// Falha esperada é sempre Resultado com ErroDeDominio. Se o domínio ou a aplicação ganhar uma
/// classe de exceção própria, o projeto passa a ter dois jeitos de tratar a mesma coisa.
/// </summary>
public sealed class PadraoDeFalhasTests
{
    private static readonly Assembly Api = typeof(Api.ReferenciaDoAssembly).Assembly;

    public static TheoryData<string> CamadasSemExcecaoPropria => new()
    {
        typeof(Domain.ReferenciaDoAssembly).Assembly.GetName().Name ?? string.Empty,
        typeof(Application.ReferenciaDoAssembly).Assembly.GetName().Name ?? string.Empty,
    };

    [Theory]
    [MemberData(nameof(CamadasSemExcecaoPropria))]
    public void Camada_nao_declara_excecao_de_negocio(string nomeDoAssembly)
    {
        var excecoes = Types.InAssembly(Assembly.Load(nomeDoAssembly))
            .That()
            .Inherit(typeof(Exception))
            .GetTypes()
            .Select(tipo => tipo.FullName);

        excecoes.ShouldBeEmpty(
            $"{nomeDoAssembly} não declara exceção: falha esperada volta como Resultado com ErroDeDominio.");
    }

    // O status de um erro sai do tipo dele, e essa conversão existe em um lugar só. Se outro ponto da
    // API passar a olhar o tipo, é porque começou a escolher resposta por conta própria.
    [Fact]
    public void Na_api_so_o_conversor_de_erros_olha_o_tipo_do_erro()
    {
        var conversor = NomeCompletoDe(typeof(ConversorDeErros));
        var leituraDoTipo = $"get_{nameof(ErroDeDominio.Tipo)}";

        var quemLeOTipo = ChamadasDoAssembly.Listar(Api)
            .Where(chamada => chamada.TipoChamado == NomeCompletoDe(typeof(ErroDeDominio)))
            .Where(chamada => chamada.MetodoChamado == leituraDoTipo)
            .Select(chamada => chamada.Chamador)
            .Where(chamador => chamador != conversor)
            .Distinct();

        var quemDeclaraOTipo = Types.InAssembly(Api)
            .That()
            .DoNotHaveName(nameof(ConversorDeErros))
            .ShouldNot()
            .HaveDependencyOn(NomeCompletoDe(typeof(TipoDeErro)))
            .GetResult()
            .FailingTypeNames ?? [];

        quemLeOTipo.Concat(quemDeclaraOTipo).ShouldBeEmpty(
            $"só {nameof(ConversorDeErros)} converte {nameof(TipoDeErro)} em resposta.");
    }

    // Endpoint devolve o Resultado ao conversor. Resposta de erro montada no endpoint é um segundo
    // jeito de falhar, com status e corpo escolhidos fora do lugar único.
    [Fact]
    public void Endpoint_nao_monta_resposta_de_erro()
    {
        string[] fabricasDeResposta = [NomeCompletoDe(typeof(TypedResults)), NomeCompletoDe(typeof(Results))];
        string[] respostasDeErro =
        [
            nameof(TypedResults.Problem),
            nameof(TypedResults.ValidationProblem),
            nameof(TypedResults.BadRequest),
            nameof(TypedResults.Unauthorized),
            nameof(TypedResults.Forbid),
            nameof(TypedResults.NotFound),
            nameof(TypedResults.Conflict),
            nameof(TypedResults.UnprocessableEntity),
            nameof(TypedResults.InternalServerError),
            nameof(TypedResults.StatusCode),
        ];
        var endpoints = NamespaceDe(typeof(SaudeEndpoints));

        var quemMontaErro = ChamadasDoAssembly.Listar(Api)
            .Where(chamada => chamada.Chamador.StartsWith(endpoints, StringComparison.Ordinal))
            .Where(chamada => fabricasDeResposta.Contains(chamada.TipoChamado))
            .Where(chamada => respostasDeErro.Contains(chamada.MetodoChamado))
            .Select(chamada => $"{chamada.Chamador} chama {chamada.MetodoChamado}")
            .Distinct();

        quemMontaErro.ShouldBeEmpty("endpoint não escolhe status de erro nem monta ProblemDetails.");
    }

    private static string NomeCompletoDe(Type tipo) =>
        tipo.FullName ?? throw new InvalidOperationException($"{tipo.Name} está sem nome completo.");

    private static string NamespaceDe(Type tipo) =>
        tipo.Namespace ?? throw new InvalidOperationException($"{tipo.Name} está sem namespace.");
}
