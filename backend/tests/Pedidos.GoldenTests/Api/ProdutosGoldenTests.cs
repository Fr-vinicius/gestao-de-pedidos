using Pedidos.GoldenTests.Formato;
using Pedidos.IntegrationTests.Suporte;
using static Pedidos.IntegrationTests.Suporte.ApiDeCadastrosExtensions;

namespace Pedidos.GoldenTests.Api;

/// <summary>As respostas de /products, do cadastro à exclusão recusada, com o preço sempre em duas casas.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class ProdutosGoldenTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private static readonly TimeSpan UmSegundo = TimeSpan.FromSeconds(1);

    [Fact]
    public async Task Cadastro_lista_detalhe_alteracao_e_exclusao()
    {
        var relogio = RelogioDaApi.NovoRelogio();
        await using var api = fabrica.ComRelogio(relogio);
        using var cliente = api.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = NovaChave();
        var corpo = new { nome = "Curso de Excel", preco = 249.9m };

        using var cadastro = await cliente.CriarAsync(Produtos, sessao.AccessToken, corpo, chave);
        using var repeticao = await cliente.CriarAsync(Produtos, sessao.AccessToken, corpo, chave);
        var excel = (await cadastro.LerJsonAsync()).Id();
        relogio.Advance(UmSegundo);
        var sql = (await cliente.CadastrarProdutoAsync(sessao, "Curso de SQL", 10m)).Id();
        await cliente.CriarPedidoAsync(sessao, new { cliente = "Maria Souza", produto_id = excel, valor = 249.90m });

        using var lista = await cliente.ObterAsync(Produtos, sessao.AccessToken);
        using var ordenada = await cliente.ObterAsync($"{Produtos}?ordem=preco:asc", sessao.AccessToken);
        using var detalhe = await cliente.ObterAsync($"{Produtos}/{excel}", sessao.AccessToken);
        relogio.Advance(UmSegundo);
        using var alteracao = await cliente.AlterarAsync($"{Produtos}/{excel}", sessao.AccessToken, new { nome = "Curso de Excel avançado", preco = 300m });
        using var exclusaoComPedido = await cliente.ExcluirAsync($"{Produtos}/{excel}", sessao.AccessToken);
        using var exclusao = await cliente.ExcluirAsync($"{Produtos}/{sql}", sessao.AccessToken);

        await Verify(new
        {
            cadastro = await cadastro.GravarAsync(),
            repeticao_com_a_mesma_chave = await repeticao.GravarAsync(),
            lista = await lista.GravarAsync(),
            lista_por_menor_preco = await ordenada.GravarAsync(),
            detalhe = await detalhe.GravarAsync(),
            alteracao = await alteracao.GravarAsync(),
            exclusao_de_produto_com_pedido = await exclusaoComPedido.GravarAsync(),
            exclusao = await exclusao.GravarAsync(),
        });
    }

    [Fact]
    public async Task Erros_de_produtos()
    {
        await using var api = fabrica.ComRelogio(RelogioDaApi.NovoRelogio());
        using var cliente = api.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var invalido = await cliente.CriarAsync(Produtos, sessao.AccessToken, new { nome = new string('x', 121), preco = 10.555m }, NovaChave());
        using var semPreco = await cliente.CriarAsync(Produtos, sessao.AccessToken, new { nome = "Curso de Excel" }, NovaChave());
        using var ordemInvalida = await cliente.ObterAsync($"{Produtos}?ordem=valor:asc", sessao.AccessToken);
        using var naoEncontrado = await cliente.AlterarAsync($"{Produtos}/{Guid.CreateVersion7()}", sessao.AccessToken, new { nome = "Curso", preco = 1m });

        await Verify(new
        {
            cadastro_invalido = await invalido.GravarAsync(),
            cadastro_sem_preco = await semPreco.GravarAsync(),
            lista_com_ordem_invalida = await ordemInvalida.GravarAsync(),
            alteracao_de_produto_que_nao_existe = await naoEncontrado.GravarAsync(),
        });
    }
}
