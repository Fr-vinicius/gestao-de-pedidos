using Pedidos.GoldenTests.Formato;
using Pedidos.IntegrationTests.Suporte;

namespace Pedidos.GoldenTests.Api;

/// <summary>As respostas de /auth como o contrato descreve: corpo, cookie e Cache-Control.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class IdentidadeGoldenTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Cadastro_login_e_sessao_atual()
    {
        const string Email = "maria.identidade@exemplo.com";
        var relogio = RelogioDaApi.NovoRelogio();
        await using var api = fabrica.ComRelogio(relogio);
        using var cliente = api.CreateClient();

        using var cadastro = await cliente.RegistrarAsync(Email);
        relogio.Advance(TimeSpan.FromMinutes(1));
        using var login = await cliente.EntrarAsync(Email);
        var sessao = await login.LerSessaoAsync(Email);
        using var me = await cliente.ObterAsync("/auth/me", sessao.AccessToken);

        await Verify(new
        {
            cadastro = await cadastro.GravarAsync(),
            login = await login.GravarAsync(),
            me = await me.GravarAsync(),
        });
    }

    [Fact]
    public async Task Erros_de_identidade()
    {
        const string Email = "joao.identidade@exemplo.com";
        await using var api = fabrica.ComRelogio(RelogioDaApi.NovoRelogio());
        using var cliente = api.CreateClient();
        using (var primeiro = await cliente.RegistrarAsync(Email))
        {
            primeiro.EnsureSuccessStatusCode();
        }

        using var invalido = await cliente.RegistrarAsync("sem-arroba", senha: "curta", nome: " ", nomeDaConta: new string('x', 121));
        using var emailRepetido = await cliente.RegistrarAsync(Email);
        using var senhaErrada = await cliente.EntrarAsync(Email, "senha-errada-1");
        using var emailSemCadastro = await cliente.EntrarAsync("ninguem.identidade@exemplo.com");
        using var semToken = await cliente.ObterAsync("/auth/me", accessToken: null);

        await Verify(new
        {
            cadastro_invalido = await invalido.GravarAsync(),
            email_ja_cadastrado = await emailRepetido.GravarAsync(),
            login_com_senha_errada = await senhaErrada.GravarAsync(),
            login_com_email_sem_cadastro = await emailSemCadastro.GravarAsync(),
            me_sem_token = await semToken.GravarAsync(),
        });
    }
}
