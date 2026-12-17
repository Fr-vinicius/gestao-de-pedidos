using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Identidade;

/// <summary>
/// Toda resposta de /auth leva Cache-Control: no-store, também as que a requisição não chega ao
/// endpoint para gerar: corpo ilegível, sessão ausente e limite estourado.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class RespostasSemCacheTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Sucesso_e_erro_de_cada_rota_de_auth_saem_com_no_store()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        using var corpoIlegivel = new StringContent("{", Encoding.UTF8, "application/json");

        using var cadastroRepetido = await cliente.RegistrarAsync(sessao.Email);
        using var cadastroInvalido = await cliente.PostAsJsonAsync("/auth/register", new { email = "x" });
        using var cadastroIlegivel = await cliente.PostAsync("/auth/register", corpoIlegivel);
        using var login = await cliente.EntrarAsync(sessao.Email);
        using var loginRecusado = await cliente.EntrarAsync(sessao.Email, senha: "outra-senha-1");
        using var renovacao = await cliente.RenovarAsync(sessao.RefreshToken);
        using var renovacaoSemCookie = await cliente.RenovarAsync(refreshToken: null);
        using var renovacaoDeOutraOrigem = await cliente.RenovarAsync(sessao.RefreshToken, origem: "https://outro.exemplo.com");
        using var me = await cliente.ObterAsync("/auth/me", sessao.AccessToken);
        using var meSemToken = await cliente.ObterAsync("/auth/me", accessToken: null);
        using var saidaSemToken = await cliente.SairAsync(accessToken: null, refreshToken: null);
        using var saida = await cliente.SairAsync(sessao.AccessToken, refreshToken: null);

        HttpResponseMessage[] respostas =
        [
            cadastroRepetido, cadastroInvalido, cadastroIlegivel, login, loginRecusado, renovacao, renovacaoSemCookie,
            renovacaoDeOutraOrigem, me, meSemToken, saidaSemToken, saida,
        ];
        respostas.ShouldAllBe(resposta => resposta.Headers.CacheControl != null && resposta.Headers.CacheControl.NoStore);
    }

    [Fact]
    public async Task Limite_estourado_em_auth_sai_com_no_store()
    {
        await using var limitada = fabrica.WithWebHostBuilder(builder => builder.UseSetting("LimitesDeRequisicao:LoginPorMinuto", "1"));
        using var cliente = limitada.CreateClient();
        var email = ApiDeIdentidadeExtensions.NovoEmail();

        using var primeira = await cliente.EntrarAsync(email);
        using var segunda = await cliente.EntrarAsync(email);

        segunda.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        segunda.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }
}
