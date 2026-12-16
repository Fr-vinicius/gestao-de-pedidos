using Pedidos.Application.Tests.Identidade.Suporte;
using Pedidos.Domain.Identidade;
using Shouldly;

namespace Pedidos.Application.Tests.Identidade;

public sealed class EntrarHandlerTests
{
    private const string SenhaErrada = "senha-errada-1";

    private readonly AmbienteDeIdentidade _ambiente = new();

    private async Task ErrarSenhaAsync(int vezes)
    {
        for (var tentativa = 0; tentativa < vezes; tentativa++)
        {
            await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, SenhaErrada);
        }
    }

    [Fact]
    public async Task Email_e_senha_certos_abrem_uma_sessao_nova()
    {
        var (usuario, sessaoDoCadastro) = await _ambiente.ComMariaCadastradaAsync();

        var resultado = await _ambiente.EntrarComAsync(" MARIA@exemplo.com ", AmbienteDeIdentidade.Senha);

        var sessao = resultado.Valor;
        sessao.AccessToken.ShouldBe($"access-2-de-{usuario.Id}");
        sessao.RefreshToken.ShouldNotBe(sessaoDoCadastro.RefreshToken);

        // Cada login abre a própria família: sair de um aparelho não derruba o outro.
        _ambiente.RefreshTokens.Itens.Count.ShouldBe(2);
        _ambiente.RefreshTokens.Itens.Select(token => token.FamiliaId).Distinct().Count().ShouldBe(2);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
    }

    [Fact]
    public async Task Senha_errada_devolve_o_erro_generico_e_grava_a_tentativa()
    {
        var (usuario, _) = await _ambiente.ComMariaCadastradaAsync();

        var resultado = await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, SenhaErrada);

        resultado.Erro.ShouldBe(ErrosDeUsuario.CredenciaisInvalidas);
        usuario.TentativasFalhas.ShouldBe(1);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
        _ambiente.RefreshTokens.Itens.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("ninguem@exemplo.com")]
    [InlineData("sem-arroba")]
    [InlineData(null)]
    public async Task Email_sem_cadastro_devolve_o_mesmo_erro_e_ainda_confere_o_hash_falso(string? email)
    {
        await _ambiente.ComMariaCadastradaAsync();

        var resultado = await _ambiente.EntrarComAsync(email, AmbienteDeIdentidade.Senha);

        resultado.Erro.ShouldBe(ErrosDeUsuario.CredenciaisInvalidas);
        _ambiente.HashDeSenha.Conferencias.ShouldBe([(_ambiente.HashDeSenha.HashFalso, AmbienteDeIdentidade.Senha)]);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Senha_ausente_e_tratada_como_senha_errada()
    {
        var (usuario, _) = await _ambiente.ComMariaCadastradaAsync();

        var resultado = await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, null);

        resultado.Erro.ShouldBe(ErrosDeUsuario.CredenciaisInvalidas);
        usuario.TentativasFalhas.ShouldBe(1);
    }

    [Fact]
    public async Task Quinta_senha_errada_bloqueia_o_usuario()
    {
        var (usuario, _) = await _ambiente.ComMariaCadastradaAsync();

        await ErrarSenhaAsync(vezes: 3);
        var quarta = await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, SenhaErrada);
        var quinta = await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, SenhaErrada);

        quarta.Erro.ShouldBe(ErrosDeUsuario.CredenciaisInvalidas);
        quinta.Erro.ShouldBe(ErrosDeUsuario.CredenciaisInvalidas);
        usuario.BloqueadoAte.ShouldBe(AmbienteDeIdentidade.Agora + Usuario.DuracaoDoBloqueio);

        // Cada tentativa foi gravada: o bloqueio vale mesmo que a próxima caia em outra instância.
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(5);
    }

    [Fact]
    public async Task Usuario_bloqueado_nao_entra_nem_com_a_senha_certa_e_a_recusa_e_igual_a_de_senha_errada()
    {
        await _ambiente.ComMariaCadastradaAsync();
        await ErrarSenhaAsync(vezes: 5);
        _ambiente.UnidadeDeTrabalho.Zerar();
        _ambiente.HashDeSenha.Conferencias.Clear();

        _ambiente.Relogio.Advance(Usuario.DuracaoDoBloqueio - TimeSpan.FromSeconds(1));
        var resultado = await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, AmbienteDeIdentidade.Senha);

        resultado.Erro.ShouldBe(ErrosDeUsuario.CredenciaisInvalidas);

        // A senha é conferida mesmo assim: a recusa do bloqueio custa o mesmo tempo que a de senha errada.
        _ambiente.HashDeSenha.Conferencias.ShouldBe(
            [(HashDeSenhaFalso.HashDe(AmbienteDeIdentidade.Senha), AmbienteDeIdentidade.Senha)]);
        _ambiente.RefreshTokens.Itens.Count.ShouldBe(1);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Passados_15_minutos_o_usuario_volta_a_entrar()
    {
        var (usuario, _) = await _ambiente.ComMariaCadastradaAsync();
        await ErrarSenhaAsync(vezes: 5);

        _ambiente.Relogio.Advance(Usuario.DuracaoDoBloqueio);
        var resultado = await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, AmbienteDeIdentidade.Senha);

        resultado.Sucesso.ShouldBeTrue();
        usuario.TentativasFalhas.ShouldBe(0);
        usuario.BloqueadoAte.ShouldBeNull();
    }

    [Fact]
    public async Task Login_certo_zera_a_contagem_de_senhas_erradas()
    {
        var (usuario, _) = await _ambiente.ComMariaCadastradaAsync();
        await ErrarSenhaAsync(vezes: 4);

        await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, AmbienteDeIdentidade.Senha);
        var depois = await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, SenhaErrada);

        depois.Erro.ShouldBe(ErrosDeUsuario.CredenciaisInvalidas);
        usuario.TentativasFalhas.ShouldBe(1);
    }
}
