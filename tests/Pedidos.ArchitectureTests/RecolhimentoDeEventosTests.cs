using NetArchTest.Rules;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Identidade;
using Pedidos.Domain.Pedidos;
using Pedidos.Infrastructure.Persistencia.Interceptors;
using Shouldly;

namespace Pedidos.ArchitectureTests;

/// <summary>
/// Quem leva os eventos para o outbox recolhe de qualquer agregado. Se passar a conhecer um agregado
/// pelo nome, os eventos dos outros deixam de sair, e ninguém percebe.
/// </summary>
public sealed class RecolhimentoDeEventosTests
{
    [Fact]
    public void Interceptor_de_eventos_nao_conhece_nenhum_agregado_pelo_nome()
    {
        string[] agregados =
        [
            NomeCompletoDe(typeof(Pedido)),
            NomeCompletoDe(typeof(Cliente)),
            NomeCompletoDe(typeof(Produto)),
            NomeCompletoDe(typeof(Conta)),
            NomeCompletoDe(typeof(Usuario)),
        ];

        var resultado = Types.InAssembly(typeof(EventosNoOutboxInterceptor).Assembly)
            .That()
            .HaveName(nameof(EventosNoOutboxInterceptor))
            .ShouldNot()
            .HaveDependencyOnAny(agregados)
            .GetResult();

        (resultado.FailingTypeNames ?? []).ShouldBeEmpty(
            "o interceptor recolhe eventos por IAgregadoComEventos, sem citar agregado.");
    }

    private static string NomeCompletoDe(Type tipo) =>
        tipo.FullName ?? throw new InvalidOperationException($"{tipo.Name} está sem nome completo.");
}
