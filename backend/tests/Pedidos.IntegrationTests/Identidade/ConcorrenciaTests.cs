using System.Net;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Identidade;

/// <summary>
/// Requisições que chegam no mesmo instante e disputam o mesmo dado. Cada caso de uso de identidade
/// pede uma trava por chave antes de ler, e o Postgres faz a fila.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class ConcorrenciaTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const int Simultaneas = 8;
    private const string SenhaErrada = "senha-errada-1";

    private const string TokensAtivosDoUsuario = """
        select count(*)::int
        from identidade.refresh_tokens token
        join identidade.usuarios usuario on usuario.id = token.usuario_id
        where usuario.email = @email and token.usado_em is null and token.revogado_em is null
        """;

    [Fact]
    public async Task Cadastros_simultaneos_do_mesmo_email_criam_uma_conta_e_os_outros_recebem_409()
    {
        using var cliente = fabrica.CreateClient();
        var email = ApiDeIdentidadeExtensions.NovoEmail();

        var respostas = await Task.WhenAll(Enumerable.Range(0, Simultaneas).Select(_ => cliente.RegistrarAsync(email)));

        try
        {
            respostas.Count(resposta => resposta.StatusCode == HttpStatusCode.Created).ShouldBe(1);
            foreach (var recusada in respostas.Where(resposta => resposta.StatusCode != HttpStatusCode.Created))
            {
                await recusada.DeveSerProblemaAsync(
                    HttpStatusCode.Conflict,
                    "E-mail já cadastrado. Entrar com este e-mail ou usar outro.",
                    codigo: "usuario.email_ja_cadastrado");
            }
        }
        finally
        {
            Descartar(respostas);
        }

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var usuarios = await conexao.UmAsync<int>(
            "select count(*)::int from identidade.usuarios where email = @email",
            ("email", email));
        usuarios.ShouldBe(1);
    }

    [Fact]
    public async Task Senhas_erradas_simultaneas_contam_todas_e_bloqueiam_o_usuario()
    {
        using var cliente = fabrica.CreateClient();
        var cadastro = await cliente.AbrirSessaoAsync();

        var respostas = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => cliente.EntrarAsync(cadastro.Email, SenhaErrada)));
        using var comASenhaCerta = await cliente.EntrarAsync(cadastro.Email);

        try
        {
            respostas.ShouldAllBe(resposta => resposta.StatusCode == HttpStatusCode.Unauthorized);
        }
        finally
        {
            Descartar(respostas);
        }

        // Sem a fila, as cinco leriam a contagem em zero, o bloqueio não viria e a senha certa entraria.
        comASenhaCerta.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var tentativas = await conexao.UmAsync<int>(
            "select tentativas_falhas from identidade.usuarios where email = @email and bloqueado_ate > now()",
            ("email", cadastro.Email));
        tentativas.ShouldBe(5);
    }

    [Fact]
    public async Task Renovacoes_simultaneas_do_mesmo_token_aceitam_uma_so_e_derrubam_a_sessao()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        var respostas = await Task.WhenAll(
            Enumerable.Range(0, Simultaneas).Select(_ => cliente.RenovarAsync(sessao.RefreshToken)));

        SessaoAberta renovada;
        try
        {
            var aceita = respostas.Where(resposta => resposta.StatusCode == HttpStatusCode.OK).ShouldHaveSingleItem();
            renovada = await aceita.LerSessaoAsync(sessao.Email);

            respostas.Where(resposta => resposta != aceita)
                .ShouldAllBe(resposta => resposta.StatusCode == HttpStatusCode.Unauthorized);
        }
        finally
        {
            Descartar(respostas);
        }

        // As recusadas chegaram com um token já usado: é reuso, e a família cai com o sucessor junto.
        using var comOSucessor = await cliente.RenovarAsync(renovada.RefreshToken);
        await comOSucessor.DeveSerProblemaAsync(
            HttpStatusCode.Unauthorized,
            "Sessão expirada. Entrar novamente para continuar.",
            codigo: "refresh_token.inativo");

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        (await conexao.UmAsync<int>(TokensAtivosDoUsuario, ("email", sessao.Email))).ShouldBe(0);
    }

    [Fact]
    public async Task Saida_simultanea_a_renovacao_nao_deixa_token_valido_na_sessao()
    {
        using var cliente = fabrica.CreateClient();
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);

        // A janela é curta: a disputa é repetida para o teste não passar por sorte.
        for (var rodada = 0; rodada < 10; rodada++)
        {
            var sessao = await cliente.AbrirSessaoAsync();

            var renovacao = cliente.RenovarAsync(sessao.RefreshToken);
            var saida = cliente.SairAsync(sessao.AccessToken, sessao.RefreshToken);
            var respostas = await Task.WhenAll(renovacao, saida);

            try
            {
                respostas[1].StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }
            finally
            {
                Descartar(respostas);
            }

            // Ganhe quem ganhar a vez, a saída revoga a sessão inteira, com o sucessor da renovação junto.
            (await conexao.UmAsync<int>(TokensAtivosDoUsuario, ("email", sessao.Email))).ShouldBe(0);
        }
    }

    private static void Descartar(IEnumerable<HttpResponseMessage> respostas)
    {
        foreach (var resposta in respostas)
        {
            resposta.Dispose();
        }
    }
}
