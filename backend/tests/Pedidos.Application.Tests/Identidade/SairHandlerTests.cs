using Pedidos.Application.Identidade;
using Pedidos.Application.Tests.Identidade.Suporte;
using Shouldly;

namespace Pedidos.Application.Tests.Identidade;

public sealed class SairHandlerTests
{
    private readonly AmbienteDeIdentidade _ambiente = new();

    [Fact]
    public async Task Sair_revoga_a_familia_inteira_do_refresh_token()
    {
        var (usuario, sessao) = await _ambiente.ComMariaCadastradaAsync();
        var renovada = (await _ambiente.Renovar.ExecutarAsync(sessao.RefreshToken, CancellationToken.None)).Valor;
        _ambiente.Autenticar(usuario);
        _ambiente.UnidadeDeTrabalho.Zerar();
        var agora = _ambiente.Relogio.GetUtcNow();

        var resultado = await _ambiente.Sair.ExecutarAsync(renovada.RefreshToken, CancellationToken.None);

        resultado.Sucesso.ShouldBeTrue();
        _ambiente.RefreshTokens.Itens.Count.ShouldBe(2);
        _ambiente.RefreshTokens.Itens.ShouldAllBe(token => token.RevogadoEm == agora);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
    }

    [Fact]
    public async Task Sair_nao_derruba_as_outras_sessoes_do_usuario()
    {
        var (usuario, sessaoDoCadastro) = await _ambiente.ComMariaCadastradaAsync();
        var outraSessao = (await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, AmbienteDeIdentidade.Senha)).Valor;
        _ambiente.Autenticar(usuario);

        await _ambiente.Sair.ExecutarAsync(sessaoDoCadastro.RefreshToken, CancellationToken.None);

        (await _ambiente.Renovar.ExecutarAsync(outraSessao.RefreshToken, CancellationToken.None)).Sucesso.ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("token-que-nunca-existiu")]
    public async Task Sair_sem_refresh_token_valido_nao_falha_nem_grava(string? refreshToken)
    {
        var (usuario, _) = await _ambiente.ComMariaCadastradaAsync();
        _ambiente.Autenticar(usuario);

        var resultado = await _ambiente.Sair.ExecutarAsync(refreshToken, CancellationToken.None);

        resultado.Sucesso.ShouldBeTrue();
        _ambiente.RefreshTokens.Itens.ShouldAllBe(token => token.RevogadoEm == null);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Ninguem_encerra_a_sessao_de_outro_usuario()
    {
        var (_, sessaoDaMaria) = await _ambiente.ComMariaCadastradaAsync();
        var (joao, _) = await _ambiente.ComMariaCadastradaAsync(email: "joao@exemplo.com");
        _ambiente.Autenticar(joao);

        var resultado = await _ambiente.Sair.ExecutarAsync(sessaoDaMaria.RefreshToken, CancellationToken.None);

        resultado.Sucesso.ShouldBeTrue();
        _ambiente.RefreshTokens.Itens.ShouldAllBe(token => token.RevogadoEm == null);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Sair_sem_usuario_na_requisicao_e_recusado()
    {
        var (_, sessao) = await _ambiente.ComMariaCadastradaAsync();

        var resultado = await _ambiente.Sair.ExecutarAsync(sessao.RefreshToken, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
        _ambiente.RefreshTokens.Itens.ShouldAllBe(token => token.RevogadoEm == null);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }
}
