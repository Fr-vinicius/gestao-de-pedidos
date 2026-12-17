using Pedidos.GoldenTests.Formato;
using Pedidos.IntegrationTests.Suporte;
using static Pedidos.IntegrationTests.Suporte.ApiDeCadastrosExtensions;

namespace Pedidos.GoldenTests.Api;

/// <summary>As respostas de /customers, do cadastro à exclusão recusada, com os headers do contrato.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class ClientesGoldenTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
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
        var corpo = new { nome = "Maria Souza", email = "maria@exemplo.com" };

        using var cadastro = await cliente.CriarAsync(Clientes, sessao.AccessToken, corpo, chave);
        using var repeticao = await cliente.CriarAsync(Clientes, sessao.AccessToken, corpo, chave);
        var maria = (await cadastro.LerJsonAsync()).Id();
        relogio.Advance(UmSegundo);
        var joao = (await cliente.CadastrarClienteAsync(sessao, "João Lima")).Id();
        await cliente.CriarPedidoAsync(sessao, new { cliente_id = maria, produto = "Curso de Excel", valor = 249.90m });

        using var lista = await cliente.ObterAsync(Clientes, sessao.AccessToken);
        using var pagina = await cliente.ObterAsync($"{Clientes}?pagina=2&tamanho=1", sessao.AccessToken);
        using var ordenada = await cliente.ObterAsync($"{Clientes}?ordem=criado_em:desc", sessao.AccessToken);
        using var detalhe = await cliente.ObterAsync($"{Clientes}/{maria}", sessao.AccessToken);
        relogio.Advance(UmSegundo);
        using var alteracao = await cliente.AlterarAsync($"{Clientes}/{maria}", sessao.AccessToken, new { nome = "Maria Souza Lima" });
        using var exclusaoComPedido = await cliente.ExcluirAsync($"{Clientes}/{maria}", sessao.AccessToken);
        using var exclusao = await cliente.ExcluirAsync($"{Clientes}/{joao}", sessao.AccessToken);

        await Verify(new
        {
            cadastro = await cadastro.GravarAsync(),
            repeticao_com_a_mesma_chave = await repeticao.GravarAsync(),
            lista = await lista.GravarAsync(),
            segunda_pagina = await pagina.GravarAsync(),
            lista_por_cadastro_mais_recente = await ordenada.GravarAsync(),
            detalhe = await detalhe.GravarAsync(),
            alteracao = await alteracao.GravarAsync(),
            exclusao_de_cliente_com_pedido = await exclusaoComPedido.GravarAsync(),
            exclusao = await exclusao.GravarAsync(),
        });
    }

    [Fact]
    public async Task Erros_de_clientes()
    {
        await using var api = fabrica.ComRelogio(RelogioDaApi.NovoRelogio());
        using var cliente = api.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = NovaChave();

        using var invalido = await cliente.CriarAsync(Clientes, sessao.AccessToken, new { nome = " ", email = "sem-arroba" }, NovaChave());
        using var semChave = await cliente.CriarAsync(Clientes, sessao.AccessToken, new { nome = "Maria Souza" }, chave: null);
        using var primeiroUsoDaChave = await cliente.CriarAsync(Clientes, sessao.AccessToken, new { nome = "Maria Souza" }, chave);
        using var chaveReutilizada = await cliente.CriarAsync(Clientes, sessao.AccessToken, new { nome = "Outro nome" }, chave);
        using var paginaInvalida = await cliente.ObterAsync($"{Clientes}?pagina=0&tamanho=101", sessao.AccessToken);
        using var ordemInvalida = await cliente.ObterAsync($"{Clientes}?ordem=data_criacao:desc", sessao.AccessToken);
        using var naoEncontrado = await cliente.ObterAsync($"{Clientes}/{Guid.CreateVersion7()}", sessao.AccessToken);
        using var semToken = await cliente.EnviarAsync(HttpMethod.Get, Clientes, accessToken: null);

        await Verify(new
        {
            cadastro_invalido = await invalido.GravarAsync(),
            cadastro_sem_idempotency_key = await semChave.GravarAsync(),
            idempotency_key_com_outro_corpo = await chaveReutilizada.GravarAsync(),
            lista_com_paginacao_invalida = await paginaInvalida.GravarAsync(),
            lista_com_ordem_invalida = await ordemInvalida.GravarAsync(),
            cliente_que_nao_existe = await naoEncontrado.GravarAsync(),
            sem_token = await semToken.GravarAsync(),
        });
    }
}
