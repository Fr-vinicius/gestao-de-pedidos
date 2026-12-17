using Pedidos.Application.Analises;
using Pedidos.GoldenTests.Formato;
using Pedidos.IntegrationTests.Suporte;
using static Pedidos.IntegrationTests.Suporte.ApiDePerguntasExtensions;
using static Pedidos.IntegrationTests.Suporte.PassoDoRoteiro;

namespace Pedidos.GoldenTests.Api;

/// <summary>
/// O fluxo de POST /analytics/ask com o modelo falso de roteiro fixo: o que o modelo recebe em cada volta
/// (instruções, ferramentas com os schemas, resultados, inclusive o recusado) e a resposta da API. O
/// relógio parado faz "hoje" ser sempre 17/12/2026 em São Paulo. E GET /analytics/ask/status, ligado e
/// desligado.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class PerguntasGoldenTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Pergunta_respondida_com_ferramentas()
    {
        var relogio = RelogioDaApi.NovoRelogio();
        var modelo = new ModeloDeRoteiro().Quando(
            PedidosDeHoje,
            PedirFerramentas(("contar_pedidos", new { periodo = "hoje" }), ("somar_valor_pedidos", new { periodo = "semana" })),
            PedirFerramentas(("somar_valor_pedidos", new { periodo = "hoje" })),
            Responder(resultados => $"Hoje foram criados 2 pedidos, somando {resultados[0].GetProperty("total_formatado").GetString()}."));
        await using var api = fabrica.ComModelo(modelo).ComRelogio(relogio);
        using var cliente = api.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await cliente.CriarPedidoEmTextoAsync(sessao);
        relogio.Advance(TimeSpan.FromSeconds(1));
        await cliente.CriarPedidoEmTextoAsync(sessao, "Ana Lima", "Curso de SQL", 89.90m);

        using var resposta = await cliente.PerguntarAsync(sessao.AccessToken, PedidosDeHoje);

        await Verify(new
        {
            conversa_com_o_modelo = modelo.Conversas.Single().Gravar(),
            resposta = await resposta.GravarAsync(),
        });
    }

    [Fact]
    public async Task Erros_das_perguntas()
    {
        var relogio = RelogioDaApi.NovoRelogio();
        var modelo = new ModeloDeRoteiro(relogio)
            .Quando(Pendentes, Falhar(ErrosDePerguntas.ProvedorIndisponivel))
            .Quando(TempoParaAprovar, PedirFerramentas(("tempo_medio_aprovacao", new { periodo = "tudo" })).Demorando(TimeSpan.FromSeconds(21)));
        await using var desligada = fabrica.ComRelogio(relogio);
        await using var ligada = fabrica.ComModelo(modelo).ComRelogio(relogio);
        using var semChave = desligada.CreateClient();
        using var cliente = ligada.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var moduloDesligado = await semChave.PerguntarAsync(sessao.AccessToken, PedidosDeHoje);
        using var vazia = await cliente.PerguntarAsync(sessao.AccessToken, "   ");
        using var longa = await cliente.PerguntarAsync(sessao.AccessToken, new string('a', 301));
        using var semToken = await cliente.PerguntarAsync(accessToken: null, PedidosDeHoje);
        using var provedorFora = await cliente.PerguntarAsync(sessao.AccessToken, Pendentes);
        using var tempoEsgotado = await cliente.PerguntarAsync(sessao.AccessToken, TempoParaAprovar);

        await Verify(new
        {
            modulo_desligado = await moduloDesligado.GravarAsync(),
            pergunta_vazia = await vazia.GravarAsync(),
            pergunta_com_mais_de_300_caracteres = await longa.GravarAsync(),
            sem_token = await semToken.GravarAsync(),
            provedor_indisponivel = await provedorFora.GravarAsync(),
            tempo_esgotado = await tempoEsgotado.GravarAsync(),
        });
    }

    [Fact]
    public async Task Status_do_modulo()
    {
        var relogio = RelogioDaApi.NovoRelogio();
        await using var desligada = fabrica.ComRelogio(relogio);
        await using var ligada = fabrica.ComModelo(new ModeloDeRoteiro()).ComRelogio(relogio);
        using var semChave = desligada.CreateClient();
        using var cliente = ligada.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var ativo = await cliente.ObterAsync(StatusDoModulo, sessao.AccessToken);
        using var desligado = await semChave.ObterAsync(StatusDoModulo, sessao.AccessToken);
        using var semToken = await cliente.ObterAsync(StatusDoModulo, accessToken: null);

        await Verify(new
        {
            modulo_ativo = await ativo.GravarAsync(),
            modulo_desligado = await desligado.GravarAsync(),
            sem_token = await semToken.GravarAsync(),
        });
    }
}
