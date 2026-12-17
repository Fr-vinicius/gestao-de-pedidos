using NetArchTest.Rules;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;
using Pedidos.Domain.Pedidos;
using Shouldly;

namespace Pedidos.ArchitectureTests;

/// <summary>
/// No domínio, um contexto só conhece o núcleo compartilhado (Comum). O que um contexto precisa de
/// outro chega por id ou por objeto de valor do núcleo, nunca pelo agregado do vizinho.
/// </summary>
public sealed class IsolamentoEntreContextosTests
{
    private static readonly string Comum = NamespaceDe(typeof(ErroDeDominio));

    private static readonly string[] Contextos =
    [
        NamespaceDe(typeof(Pedido)),
        NamespaceDe(typeof(Cliente)),
        NamespaceDe(typeof(Produto)),
        NamespaceDe(typeof(Conta)),
    ];

    public static TheoryData<string> ContextosDoDominio => new(Contextos);

    [Theory]
    [MemberData(nameof(ContextosDoDominio))]
    public void Contexto_nao_depende_de_outro_contexto(string contexto)
    {
        var outrosContextos = Contextos.Where(outro => outro != contexto).ToArray();

        NaoDependeDe(contexto, outrosContextos);
    }

    [Fact]
    public void Nucleo_compartilhado_nao_depende_de_nenhum_contexto() =>
        NaoDependeDe(Comum, Contextos);

    [Fact]
    public void Todo_tipo_do_dominio_mora_em_um_contexto_ou_no_nucleo_compartilhado()
    {
        var namespacesConhecidos = Contextos.Append(Comum).ToArray();

        var tiposSoltos = Types.InAssembly(typeof(Domain.ReferenciaDoAssembly).Assembly)
            .GetTypes()
            .Where(tipo => tipo != typeof(Domain.ReferenciaDoAssembly))
            .Where(tipo => !namespacesConhecidos.Contains(tipo.Namespace))
            .Where(tipo => tipo.DeclaringType is null && !tipo.Name.StartsWith('<'))
            .Select(tipo => tipo.FullName);

        tiposSoltos.ShouldBeEmpty();
    }

    // Contas, usuários e refresh tokens não têm Row Level Security, porque o login acha o usuário antes
    // de saber a conta. O que os protege é só os casos de uso de Identidade chegarem a eles.
    [Fact]
    public void Na_aplicacao_so_identidade_usa_o_contexto_de_identidade()
    {
        var identidadeNaAplicacao = NamespaceDe(typeof(Application.Identidade.Sessao));

        var resultado = Types.InAssembly(typeof(Application.ReferenciaDoAssembly).Assembly)
            .That()
            .DoNotResideInNamespace(identidadeNaAplicacao)
            .ShouldNot()
            .HaveDependencyOnAny(identidadeNaAplicacao, NamespaceDe(typeof(Conta)))
            .GetResult();

        (resultado.FailingTypeNames ?? []).ShouldBeEmpty(
            "fora de Identidade, a aplicação conhece a conta e o usuário só pelo id.");
    }

    // Clientes e Catálogo são cadastros independentes. O que os dois dividem (paginação, filtro por
    // nome) mora no compartilhado da aplicação, e não em um deles.
    [Fact]
    public void Na_aplicacao_clientes_nao_usa_nada_do_catalogo() =>
        NaAplicacaoNaoDependeDe(
            NamespaceDe(typeof(Application.Clientes.ClienteCadastrado)),
            NamespaceDe(typeof(Application.Catalogo.ProdutoCadastrado)),
            NamespaceDe(typeof(Produto)));

    [Fact]
    public void Na_aplicacao_catalogo_nao_usa_nada_de_clientes() =>
        NaAplicacaoNaoDependeDe(
            NamespaceDe(typeof(Application.Catalogo.ProdutoCadastrado)),
            NamespaceDe(typeof(Application.Clientes.ClienteCadastrado)),
            NamespaceDe(typeof(Cliente)));

    // Pedidos usa os cadastros pelo que eles expõem (repositório e agregado), e não o contrário: se um
    // cadastro passasse a conhecer o pedido, os dois contextos dependeriam um do outro.
    [Theory]
    [InlineData(typeof(Application.Clientes.ClienteCadastrado))]
    [InlineData(typeof(Application.Catalogo.ProdutoCadastrado))]
    public void Na_aplicacao_os_cadastros_nao_usam_nada_de_pedidos(Type ancoraDoCadastro) =>
        NaAplicacaoNaoDependeDe(
            NamespaceDe(ancoraDoCadastro),
            NamespaceDe(typeof(Application.Pedidos.PedidoRegistrado)),
            NamespaceDe(typeof(Pedido)));

    // Análises só lê: nenhuma porta de escrita e nenhum agregado, só as consultas dela. Um desvio do
    // modelo não tem por onde gravar, nem dentro do caso de uso.
    [Fact]
    public void Na_aplicacao_analises_so_le() =>
        NaAplicacaoNaoDependeDe(
            NamespaceDe(typeof(Application.Analises.IConsultaDeAnalises)),
            NomeDe(typeof(Application.Comum.IUnidadeDeTrabalho)),
            NomeDe(typeof(Application.Pedidos.IPedidoRepository)),
            NomeDe(typeof(Pedido)),
            NamespaceDe(typeof(Application.Clientes.ClienteCadastrado)),
            NamespaceDe(typeof(Cliente)),
            NamespaceDe(typeof(Application.Catalogo.ProdutoCadastrado)),
            NamespaceDe(typeof(Produto)));

    // Análises é a ponta: nenhum outro contexto depende dela.
    [Theory]
    [InlineData(typeof(Application.Pedidos.PedidoRegistrado))]
    [InlineData(typeof(Application.Clientes.ClienteCadastrado))]
    [InlineData(typeof(Application.Catalogo.ProdutoCadastrado))]
    [InlineData(typeof(Application.Identidade.Sessao))]
    public void Na_aplicacao_nenhum_contexto_usa_analises(Type ancoraDoContexto) =>
        NaAplicacaoNaoDependeDe(NamespaceDe(ancoraDoContexto), NamespaceDe(typeof(Application.Analises.IConsultaDeAnalises)));

    private static void NaAplicacaoNaoDependeDe(string namespaceAvaliado, params string[] namespacesProibidos)
    {
        var resultado = Types.InAssembly(typeof(Application.ReferenciaDoAssembly).Assembly)
            .That()
            .ResideInNamespace(namespaceAvaliado)
            .ShouldNot()
            .HaveDependencyOnAny(namespacesProibidos)
            .GetResult();

        (resultado.FailingTypeNames ?? []).ShouldBeEmpty(
            $"{namespaceAvaliado} não pode depender de: {string.Join(", ", namespacesProibidos)}");
    }

    private static void NaoDependeDe(string namespaceAvaliado, string[] namespacesProibidos)
    {
        var resultado = Types.InAssembly(typeof(Domain.ReferenciaDoAssembly).Assembly)
            .That()
            .ResideInNamespace(namespaceAvaliado)
            .ShouldNot()
            .HaveDependencyOnAny(namespacesProibidos)
            .GetResult();

        var tiposInfratores = resultado.FailingTypeNames ?? [];

        tiposInfratores.ShouldBeEmpty(
            $"{namespaceAvaliado} não pode depender de: {string.Join(", ", namespacesProibidos)}");
    }

    private static string NomeDe(Type tipo) =>
        tipo.FullName ?? throw new InvalidOperationException($"{tipo.Name} está sem nome.");

    private static string NamespaceDe(Type ancora) =>
        ancora.Namespace ?? throw new InvalidOperationException($"{ancora.Name} está sem namespace.");
}
