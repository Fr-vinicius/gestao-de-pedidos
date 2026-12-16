using System.Net;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.Net.Http.Headers;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Identidade;

[Collection(ColecaoDeBanco.Nome)]
public sealed class SessaoAtualTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string SemSessao = "Sessão ausente ou expirada. Entrar novamente para continuar.";

    [Fact]
    public async Task Me_devolve_o_usuario_e_a_conta_do_token()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync(nome: "Maria Souza", nomeDaConta: "Loja da Maria");
        var token = new JsonWebToken(sessao.AccessToken);

        using var resposta = await cliente.ObterAsync("/auth/me", sessao.AccessToken);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        resposta.Headers.CacheControl?.NoStore.ShouldBeTrue();

        var corpo = await resposta.LerJsonAsync();
        var usuario = corpo.GetProperty("usuario");
        usuario.GetProperty("id").GetString().ShouldBe(token.Subject);
        usuario.GetProperty("nome").GetString().ShouldBe("Maria Souza");
        usuario.GetProperty("email").GetString().ShouldBe(sessao.Email);
        usuario.EnumerateObject().Select(campo => campo.Name).ShouldBe(["id", "nome", "email"]);

        var conta = corpo.GetProperty("conta");
        conta.GetProperty("id").GetString().ShouldBe(token.GetClaim("conta_id").Value);
        conta.GetProperty("nome").GetString().ShouldBe("Loja da Maria");
        conta.EnumerateObject().Select(campo => campo.Name).ShouldBe(["id", "nome"]);
    }

    [Fact]
    public async Task Me_sem_token_devolve_401_em_problem_details_com_trace_id()
    {
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.ObterAsync("/auth/me", accessToken: null);

        await resposta.DeveSerProblemaAsync(HttpStatusCode.Unauthorized, SemSessao);
        resposta.Headers.WwwAuthenticate.ShouldHaveSingleItem().Scheme.ShouldBe("Bearer");
    }

    [Fact]
    public async Task Access_token_leva_usuario_conta_e_jti_e_vale_15_minutos()
    {
        using var cliente = fabrica.CreateClient();
        var primeira = new JsonWebToken((await cliente.AbrirSessaoAsync()).AccessToken);
        var segunda = new JsonWebToken((await cliente.AbrirSessaoAsync()).AccessToken);

        Guid.TryParse(primeira.Subject, out _).ShouldBeTrue();
        Guid.TryParse(primeira.GetClaim("conta_id").Value, out _).ShouldBeTrue();
        Guid.TryParse(primeira.Id, out _).ShouldBeTrue();
        primeira.Issuer.ShouldBe(ApiFactory.Emissor);
        primeira.Audiences.ShouldBe([ApiFactory.Audiencia]);
        (primeira.ValidTo - primeira.IssuedAt).ShouldBe(TimeSpan.FromMinutes(15));
        primeira.Alg.ShouldBe("HS256");

        segunda.Id.ShouldNotBe(primeira.Id);
        segunda.GetClaim("conta_id").Value.ShouldNotBe(primeira.GetClaim("conta_id").Value);
    }

    [Fact]
    public async Task Duas_contas_nao_se_veem_em_me()
    {
        using var cliente = fabrica.CreateClient();
        var maria = await cliente.AbrirSessaoAsync(nome: "Maria Souza", nomeDaConta: "Loja da Maria");
        var joao = await cliente.AbrirSessaoAsync(nome: "João Lima", nomeDaConta: "Oficina do João");

        using var respostaDaMaria = await cliente.ObterAsync("/auth/me", maria.AccessToken);
        using var respostaDoJoao = await cliente.ObterAsync("/auth/me", joao.AccessToken);

        var textoDaMaria = (await respostaDaMaria.LerJsonAsync()).GetRawText();
        var textoDoJoao = (await respostaDoJoao.LerJsonAsync()).GetRawText();

        textoDaMaria.ShouldContain("Loja da Maria");
        textoDaMaria.ShouldContain(maria.Email);
        textoDaMaria.ShouldNotContain("Oficina do João");
        textoDaMaria.ShouldNotContain(joao.Email);

        textoDoJoao.ShouldContain("Oficina do João");
        textoDoJoao.ShouldContain(joao.Email);
        textoDoJoao.ShouldNotContain("Loja da Maria");
        textoDoJoao.ShouldNotContain(maria.Email);
    }

    [Fact]
    public async Task Token_que_aponta_o_usuario_de_uma_conta_e_a_conta_de_outra_e_sessao_invalida()
    {
        using var cliente = fabrica.CreateClient();
        var maria = new JsonWebToken((await cliente.AbrirSessaoAsync()).AccessToken);
        var joao = new JsonWebToken((await cliente.AbrirSessaoAsync()).AccessToken);
        var misturado = TokenDeTeste.Emitir(
            Guid.Parse(maria.Subject),
            Guid.Parse(joao.GetClaim("conta_id").Value),
            DateTime.UtcNow.AddMinutes(15));

        using var resposta = await cliente.ObterAsync("/auth/me", misturado);

        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.Unauthorized,
            "Sessão inválida. Entrar novamente para continuar.",
            codigo: "sessao.invalida");
    }

    public static TheoryData<string, string, string, int> TokensRecusados => new()
    {
        { "vencido além da tolerância", ApiFactory.Emissor, ApiFactory.Audiencia, -60 },
        { "de outro emissor", "outro-emissor", ApiFactory.Audiencia, 900 },
        { "para outra audiência", ApiFactory.Emissor, "outra-audiencia", 900 },
    };

    [Theory]
    [MemberData(nameof(TokensRecusados))]
    public async Task Token_recusado_devolve_401(string caso, string emissor, string audiencia, int segundosAteVencer)
    {
        using var cliente = fabrica.CreateClient();
        var valido = new JsonWebToken((await cliente.AbrirSessaoAsync()).AccessToken);
        var token = TokenDeTeste.Emitir(
            Guid.Parse(valido.Subject),
            Guid.Parse(valido.GetClaim("conta_id").Value),
            DateTime.UtcNow.AddSeconds(segundosAteVencer),
            emissor,
            audiencia);

        using var resposta = await cliente.ObterAsync("/auth/me", token);

        await resposta.DeveSerProblemaAsync(HttpStatusCode.Unauthorized, SemSessao);
        resposta.Headers.Contains(HeaderNames.WWWAuthenticate).ShouldBeTrue(caso);
    }

    [Fact]
    public async Task Token_assinado_com_outra_chave_devolve_401()
    {
        using var cliente = fabrica.CreateClient();
        var valido = new JsonWebToken((await cliente.AbrirSessaoAsync()).AccessToken);
        var forjado = TokenDeTeste.Emitir(
            Guid.Parse(valido.Subject),
            Guid.Parse(valido.GetClaim("conta_id").Value),
            DateTime.UtcNow.AddMinutes(15),
            chave: "outra-chave-de-teste-outra-chave-de-teste");

        using var resposta = await cliente.ObterAsync("/auth/me", forjado);

        await resposta.DeveSerProblemaAsync(HttpStatusCode.Unauthorized, SemSessao);
    }

    [Fact]
    public async Task Token_vencido_ha_menos_de_30_segundos_ainda_e_aceito()
    {
        using var cliente = fabrica.CreateClient();
        var valido = new JsonWebToken((await cliente.AbrirSessaoAsync()).AccessToken);
        var recemVencido = TokenDeTeste.Emitir(
            Guid.Parse(valido.Subject),
            Guid.Parse(valido.GetClaim("conta_id").Value),
            DateTime.UtcNow.AddSeconds(-10));

        using var resposta = await cliente.ObterAsync("/auth/me", recemVencido);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
