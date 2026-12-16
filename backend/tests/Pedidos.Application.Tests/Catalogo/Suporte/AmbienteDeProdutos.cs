using Microsoft.Extensions.Time.Testing;
using Pedidos.Application.Catalogo;
using Pedidos.Application.Catalogo.AlterarProduto;
using Pedidos.Application.Catalogo.CadastrarProduto;
using Pedidos.Application.Catalogo.ExcluirProduto;
using Pedidos.Application.Catalogo.ListarProdutos;
using Pedidos.Application.Catalogo.ObterProduto;
using Pedidos.Application.Tests.Suporte;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Catalogo.Suporte;

/// <summary>Os casos de uso de produtos ligados a portas em memória, com uma conta na sessão.</summary>
internal sealed class AmbienteDeProdutos
{
    public static readonly DateTimeOffset Agora = new(2026, 12, 17, 14, 32, 5, TimeSpan.Zero);

    public static readonly ContaId Conta = new(Guid.Parse("0193f6a0-0000-7000-8000-00000000000a"));
    public static readonly ContaId OutraConta = new(Guid.Parse("0193f6a0-0000-7000-8000-00000000000b"));

    public AmbienteDeProdutos()
    {
        Sessao = new SessaoFalsa { ContaId = Conta };
        Produtos = new ProdutosEmMemoria(Sessao);
    }

    public FakeTimeProvider Relogio { get; } = new(Agora);

    public SessaoFalsa Sessao { get; }

    public ProdutosEmMemoria Produtos { get; }

    public GeradorDeIdSequencial Ids { get; } = new();

    public UnidadeDeTrabalhoFalsa UnidadeDeTrabalho { get; } = new();

    public CadastrarProdutoHandler Cadastrar => new(Sessao, Produtos, Ids, UnidadeDeTrabalho, Relogio);

    public AlterarProdutoHandler Alterar => new(Sessao, Produtos, UnidadeDeTrabalho);

    public ExcluirProdutoHandler Excluir => new(Sessao, Produtos, UnidadeDeTrabalho);

    public ObterProdutoHandler Obter => new(Sessao, new ConsultaDeProdutosEmMemoria(Produtos));

    public ListarProdutosHandler Listar => new(Sessao, new ConsultaDeProdutosEmMemoria(Produtos));

    /// <summary>Cadastra pela conta pedida e volta à conta de antes. Zera a contagem de gravações.</summary>
    public async Task<ProdutoCadastrado> ComProdutoAsync(string nome = "Curso de Excel", decimal preco = 249.90m, ContaId? conta = null)
    {
        var contaDaSessao = Sessao.ContaId;
        Sessao.ContaId = conta ?? contaDaSessao;

        var resultado = await Cadastrar.ExecutarAsync(new CadastrarProdutoComando(nome, preco), CancellationToken.None);

        resultado.Erro.ShouldBeNull();
        Sessao.ContaId = contaDaSessao;
        UnidadeDeTrabalho.Zerar();

        return resultado.Valor;
    }
}
