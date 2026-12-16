using Microsoft.Extensions.Time.Testing;
using Pedidos.Application.Pedidos;
using Pedidos.Application.Pedidos.CriarPedido;
using Pedidos.Application.Pedidos.ListarPedidos;
using Pedidos.Application.Pedidos.ObterPedido;
using Pedidos.Application.Pedidos.ProcessarPedido;
using Pedidos.Application.Pedidos.ResumirPedidos;
using Pedidos.Application.Tests.Catalogo.Suporte;
using Pedidos.Application.Tests.Clientes.Suporte;
using Pedidos.Application.Tests.Suporte;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;
using Shouldly;

namespace Pedidos.Application.Tests.Pedidos.Suporte;

/// <summary>Os casos de uso de pedidos ligados a portas em memória, com uma conta na sessão.</summary>
internal sealed class AmbienteDePedidos
{
    public static readonly DateTimeOffset Agora = new(2026, 12, 17, 14, 32, 5, TimeSpan.Zero);

    public static readonly ContaId Conta = new(Guid.Parse("0193f6a0-0000-7000-8000-00000000000a"));
    public static readonly ContaId OutraConta = new(Guid.Parse("0193f6a0-0000-7000-8000-00000000000b"));

    public AmbienteDePedidos()
    {
        Sessao = new SessaoFalsa { ContaId = Conta };
        Clientes = new ClientesEmMemoria(Sessao, Travas);
        Produtos = new ProdutosEmMemoria(Sessao, Travas);
        Pedidos = new PedidosEmMemoria(Sessao);
        Metricas = new MetricasDePedidos(Medidores);
    }

    public FakeTimeProvider Relogio { get; } = new(Agora);

    public SessaoFalsa Sessao { get; }

    /// <summary>As travas pedidas aos dois repositórios de cadastro, na ordem em que foram pedidas.</summary>
    public List<string> Travas { get; } = [];

    public ClientesEmMemoria Clientes { get; }

    public ProdutosEmMemoria Produtos { get; }

    public PedidosEmMemoria Pedidos { get; }

    public GeradorDeIdSequencial Ids { get; } = new();

    public UnidadeDeTrabalhoFalsa UnidadeDeTrabalho { get; } = new();

    public MensagensProcessadasEmMemoria MensagensProcessadas { get; } = new();

    /// <summary>A fábrica das métricas deste ambiente: as medidas dele não se misturam com as de outro teste.</summary>
    public FabricaDeMedidores Medidores { get; } = new();

    public MetricasDePedidos Metricas { get; }

    public CriarPedidoHandler Criar => new(Sessao, Clientes, Produtos, Pedidos, Ids, UnidadeDeTrabalho, Metricas, Relogio);

    public ListarPedidosHandler Listar => new(Sessao, new ConsultaDePedidosEmMemoria(Pedidos));

    public ObterPedidoHandler Obter => new(Sessao, new ConsultaDePedidosEmMemoria(Pedidos));

    public ResumirPedidosHandler Resumir => new(Sessao, new ConsultaDePedidosEmMemoria(Pedidos));

    public ProcessarPedidoHandler Processar =>
        new(Sessao, Pedidos, MensagensProcessadas, UnidadeDeTrabalho, EsperaDoProcessamento.Padrao, Metricas, Relogio);

    public Cliente ComCliente(string nome = "Maria Souza", string? email = null, ContaId? conta = null)
    {
        var cliente = Cliente.Cadastrar(
            new ClienteId(Ids.Novo()),
            conta ?? Conta,
            NomeDoCliente.Criar(nome).Valor,
            email is null ? null : Email.Criar(email).Valor,
            Agora.AddDays(-1));

        Clientes.Adicionar(cliente);
        return cliente;
    }

    public Produto ComProduto(string nome = "Curso de Excel", decimal preco = 249.90m, ContaId? conta = null)
    {
        var produto = Produto.Cadastrar(
            new ProdutoId(Ids.Novo()),
            conta ?? Conta,
            NomeDoProduto.Criar(nome).Valor,
            Dinheiro.Criar(preco).Valor,
            Agora.AddDays(-1));

        Produtos.Adicionar(produto);
        return produto;
    }

    /// <summary>Cria o pedido pelo caso de uso, na conta pedida, e volta à conta de antes. Zera a contagem de gravações e as travas.</summary>
    public async Task<Pedido> ComPedidoAsync(
        string cliente = "Maria Souza",
        string produto = "Curso de Excel",
        decimal valor = 249.90m,
        ContaId? conta = null)
    {
        var contaDaSessao = Sessao.ContaId;
        Sessao.ContaId = conta ?? contaDaSessao;

        var resultado = await Criar.ExecutarAsync(
            new CriarPedidoComando(cliente, null, produto, null, valor),
            CancellationToken.None);

        resultado.Erro.ShouldBeNull();
        Sessao.ContaId = contaDaSessao;
        UnidadeDeTrabalho.Zerar();
        Travas.Clear();

        return Pedidos.Itens.Single(pedido => pedido.Id == resultado.Valor.Id);
    }
}
