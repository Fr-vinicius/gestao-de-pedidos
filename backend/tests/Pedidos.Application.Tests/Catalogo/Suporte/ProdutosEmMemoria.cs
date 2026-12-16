using Pedidos.Application.Catalogo;
using Pedidos.Application.Tests.Suporte;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Tests.Catalogo.Suporte;

/// <summary>Guarda os produtos de todas as contas e, como o banco, só mostra os da conta da sessão.</summary>
internal sealed class ProdutosEmMemoria(SessaoFalsa sessao, List<string>? travas = null) : IProdutoRepository
{
    public List<Produto> Itens { get; } = [];

    public HashSet<ProdutoId> ComPedidos { get; } = [];

    /// <summary>Os produtos travados, na ordem. Em memória não há concorrência: quem prova a fila é a integração.</summary>
    public List<ProdutoId> Travados { get; } = [];

    /// <summary>Toda trava pedida, na ordem, numa lista que pode ser dividida com outro repositório.</summary>
    public List<string> Travas { get; } = travas ?? [];

    /// <summary>O que acontece enquanto alguém espera a trava de um produto: é onde outra requisição o exclui.</summary>
    public Action<ProdutoId>? EnquantoEsperaATrava { get; set; }

    public IEnumerable<Produto> DaContaDaSessao => Itens.Where(produto => produto.ContaId == sessao.ContaId);

    public Task TravarAsync(ProdutoId id, CancellationToken cancellationToken)
    {
        Travados.Add(id);
        Travas.Add($"produto:{id}");
        EnquantoEsperaATrava?.Invoke(id);
        return Task.CompletedTask;
    }

    public Task TravarNomeAsync(ContaId conta, NomeDoProduto nome, CancellationToken cancellationToken)
    {
        Travas.Add($"nome de produto:{TextoDeNome.ParaComparar(nome.Valor)}");
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Produto>> ListarPorNomeAsync(NomeDoProduto nome, CancellationToken cancellationToken)
    {
        var procurado = TextoDeNome.ParaComparar(nome.Valor);

        return Task.FromResult<IReadOnlyList<Produto>>(
            [.. DaContaDaSessao.Where(produto => TextoDeNome.ParaComparar(produto.Nome.Valor) == procurado).OrderBy(produto => produto.Id.Valor)]);
    }

    public Task<Produto?> ObterPorIdAsync(ProdutoId id, CancellationToken cancellationToken) =>
        Task.FromResult(DaContaDaSessao.SingleOrDefault(produto => produto.Id == id));

    public Task<bool> TemPedidosAsync(ProdutoId id, CancellationToken cancellationToken) =>
        Task.FromResult(ComPedidos.Contains(id));

    public void Adicionar(Produto produto) => Itens.Add(produto);

    public void Remover(Produto produto) => Itens.Remove(produto);
}
