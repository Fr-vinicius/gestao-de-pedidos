using Pedidos.GoldenTests.Formato;
using Pedidos.IntegrationTests.Suporte;
using static Pedidos.IntegrationTests.Suporte.ApiDeCadastrosExtensions;

namespace Pedidos.GoldenTests.Api;

/// <summary>
/// As respostas de /orders: os três endpoints do enunciado com os seis atributos do pedido, e o que o
/// contrato acrescenta (criação por id, nome ambíguo, resumo, idempotência).
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class PedidosGoldenTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string Pedidos = ApiDePedidosExtensions.Pedidos;

    private static readonly TimeSpan UmSegundo = TimeSpan.FromSeconds(1);

    [Fact]
    public async Task Criacao_em_texto_e_por_id()
    {
        var relogio = RelogioDaApi.NovoRelogio();
        await using var api = fabrica.ComRelogio(relogio);
        using var cliente = api.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var emTexto = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Maria Souza", produto = "Curso de Excel", valor = 249.90m },
            NovaChave());
        var criado = await emTexto.LerJsonAsync();
        relogio.Advance(UmSegundo);
        var chave = NovaChave();
        var porId = new { cliente_id = criado.ClienteId(), produto_id = criado.ProdutoId(), valor = 199.9m };
        using var criadoPorId = await cliente.CriarAsync(Pedidos, sessao.AccessToken, porId, chave);
        relogio.Advance(UmSegundo);
        using var repeticao = await cliente.CriarAsync(Pedidos, sessao.AccessToken, porId, chave);

        await Verify(new
        {
            em_texto = await emTexto.GravarAsync(),
            por_id = await criadoPorId.GravarAsync(),
            repeticao_com_a_mesma_chave = await repeticao.GravarAsync(),
        });
    }

    [Fact]
    public async Task Erros_da_criacao()
    {
        var relogio = RelogioDaApi.NovoRelogio();
        await using var api = fabrica.ComRelogio(relogio);
        using var cliente = api.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarClienteAsync(sessao, "Maria Souza", "maria@exemplo.com");
        relogio.Advance(UmSegundo);
        await cliente.CadastrarClienteAsync(sessao, "maria souza");
        var chave = NovaChave();

        using var nomeAmbiguo = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Maria  Souza ", produto = "Curso de Excel", valor = 249.90m },
            NovaChave());
        using var invalido = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Ana Lima", cliente_id = Guid.CreateVersion7(), valor = 10.555m },
            NovaChave());
        using var vazio = await cliente.CriarAsync(Pedidos, sessao.AccessToken, new { }, NovaChave());
        using var produtoQueNaoExiste = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Ana Lima", produto_id = Guid.CreateVersion7(), valor = 10m },
            NovaChave());
        using var semChave = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Ana Lima", produto = "Curso de SQL", valor = 10m },
            chave: null);
        using var primeiroUsoDaChave = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Ana Lima", produto = "Curso de SQL", valor = 10m },
            chave);
        using var chaveReutilizada = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Ana Lima", produto = "Curso de SQL", valor = 20m },
            chave);

        await Verify(new
        {
            nome_de_cliente_com_mais_de_um_cadastro = await nomeAmbiguo.GravarAsync(),
            duas_formas_do_cliente_e_valor_invalido = await invalido.GravarAsync(),
            corpo_vazio = await vazio.GravarAsync(),
            produto_que_nao_existe = await produtoQueNaoExiste.GravarAsync(),
            sem_idempotency_key = await semChave.GravarAsync(),
            idempotency_key_com_outro_corpo = await chaveReutilizada.GravarAsync(),
        });
    }

    [Fact]
    public async Task Lista_detalhe_e_resumo()
    {
        var relogio = RelogioDaApi.NovoRelogio();
        await using var api = fabrica.ComRelogio(relogio);
        using var cliente = api.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var primeiro = await cliente.CriarPedidoEmTextoAsync(sessao);
        relogio.Advance(UmSegundo);
        await cliente.CriarPedidoEmTextoAsync(sessao, "Ana Lima", "Curso de SQL", 89.90m);

        using var lista = await cliente.ObterAsync(Pedidos, sessao.AccessToken);
        using var filtrada = await cliente.ObterAsync($"{Pedidos}?status=Pendente&busca=excel&ordem=valor:asc&pagina=1&tamanho=10", sessao.AccessToken);
        using var filtroInvalido = await cliente.ObterAsync($"{Pedidos}?status=pendente&ordem=status:asc", sessao.AccessToken);
        using var detalhe = await cliente.ObterAsync($"{Pedidos}/{primeiro.Id()}", sessao.AccessToken);
        using var naoEncontrado = await cliente.ObterAsync($"{Pedidos}/{Guid.CreateVersion7()}", sessao.AccessToken);
        using var resumo = await cliente.ObterAsync(ApiDePedidosExtensions.Resumo, sessao.AccessToken);

        await Verify(new
        {
            lista = await lista.GravarAsync(),
            lista_com_filtros_ordem_e_paginacao = await filtrada.GravarAsync(),
            lista_com_filtros_invalidos = await filtroInvalido.GravarAsync(),
            detalhe = await detalhe.GravarAsync(),
            pedido_que_nao_existe = await naoEncontrado.GravarAsync(),
            resumo = await resumo.GravarAsync(),
        });
    }
}
