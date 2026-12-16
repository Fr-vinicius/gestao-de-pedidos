using System.Reflection;
using NetArchTest.Rules;
using Shouldly;

namespace Pedidos.ArchitectureTests;

/// <summary>
/// Falha esperada é sempre Resultado com ErroDeDominio. Se o domínio ou a aplicação ganhar uma
/// classe de exceção própria, o projeto passa a ter dois jeitos de tratar a mesma coisa.
/// </summary>
public sealed class PadraoDeFalhasTests
{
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
}
