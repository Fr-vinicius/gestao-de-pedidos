using Pedidos.Application.Identidade;
using Pedidos.Application.Tests.Identidade.Suporte;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;
using Shouldly;

namespace Pedidos.Application.Tests.Identidade;

public sealed class RenovarSessaoHandlerTests
{
    private readonly AmbienteDeIdentidade _ambiente = new();

    private Task<Resultado<Sessao>> RenovarAsync(string? refreshToken) =>
        _ambiente.Renovar.ExecutarAsync(refreshToken, CancellationToken.None);

    [Fact]
    public async Task Renovar_troca_o_refresh_token_por_outro_da_mesma_familia()
    {
        var (usuario, sessao) = await _ambiente.ComMariaCadastradaAsync();
        _ambiente.Relogio.Advance(TimeSpan.FromMinutes(10));
        var agora = _ambiente.Relogio.GetUtcNow();

        var resultado = await RenovarAsync(sessao.RefreshToken);

        var renovada = resultado.Valor;
        renovada.RefreshToken.ShouldNotBe(sessao.RefreshToken);
        renovada.AccessToken.ShouldBe($"access-2-de-{usuario.Id}");
        renovada.AccessTokenExpiraEm.ShouldBe(agora + AccessToken.Validade);
        renovada.RefreshTokenExpiraEm.ShouldBe(agora + RefreshToken.Validade);

        _ambiente.RefreshTokens.Itens.Count.ShouldBe(2);
        var anterior = _ambiente.RefreshTokens.Itens[0];
        var sucessor = _ambiente.RefreshTokens.Itens[1];
        anterior.UsadoEm.ShouldBe(agora);
        sucessor.FamiliaId.ShouldBe(anterior.FamiliaId);
        sucessor.TokenHash.ShouldBe(_ambiente.Emissor.HashDoRefreshToken(renovada.RefreshToken));
        sucessor.EstaAtivo(agora).ShouldBeTrue();
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
    }

    [Fact]
    public async Task Sessao_renovada_segue_renovando_com_o_token_novo()
    {
        var (_, sessao) = await _ambiente.ComMariaCadastradaAsync();

        var primeira = await RenovarAsync(sessao.RefreshToken);
        var segunda = await RenovarAsync(primeira.Valor.RefreshToken);

        segunda.Sucesso.ShouldBeTrue();
        _ambiente.RefreshTokens.Itens.Select(token => token.FamiliaId).Distinct().Count().ShouldBe(1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("token-que-nunca-existiu")]
    public async Task Token_ausente_ou_desconhecido_e_recusado_e_nada_e_gravado(string? refreshToken)
    {
        await _ambiente.ComMariaCadastradaAsync();

        var resultado = await RenovarAsync(refreshToken);

        resultado.Erro.ShouldBe(ErrosDeRefreshToken.Inativo);
        _ambiente.RefreshTokens.Itens.Count.ShouldBe(1);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Token_ja_usado_que_reaparece_derruba_a_familia_inteira()
    {
        var (_, sessao) = await _ambiente.ComMariaCadastradaAsync();
        var renovada = (await RenovarAsync(sessao.RefreshToken)).Valor;
        _ambiente.UnidadeDeTrabalho.Zerar();
        var agora = _ambiente.Relogio.GetUtcNow();

        var reuso = await RenovarAsync(sessao.RefreshToken);

        reuso.Erro.ShouldBe(ErrosDeRefreshToken.Inativo);
        _ambiente.RefreshTokens.Itens.Count.ShouldBe(2);
        _ambiente.RefreshTokens.Itens.ShouldAllBe(token => token.RevogadoEm == agora);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);

        // O sucessor, que estava valendo, caiu junto: quem roubou o token não segue com a sessão.
        var comOSucessor = await RenovarAsync(renovada.RefreshToken);
        comOSucessor.Erro.ShouldBe(ErrosDeRefreshToken.Inativo);
    }

    [Fact]
    public async Task Reuso_derruba_so_a_familia_do_token_e_nao_as_outras_sessoes_do_usuario()
    {
        var (_, sessaoDoCadastro) = await _ambiente.ComMariaCadastradaAsync();
        var outraSessao = (await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, AmbienteDeIdentidade.Senha)).Valor;
        await RenovarAsync(sessaoDoCadastro.RefreshToken);

        await RenovarAsync(sessaoDoCadastro.RefreshToken);

        (await RenovarAsync(outraSessao.RefreshToken)).Sucesso.ShouldBeTrue();
    }

    [Fact]
    public async Task Token_expirado_e_recusado()
    {
        var (_, sessao) = await _ambiente.ComMariaCadastradaAsync();

        _ambiente.Relogio.Advance(RefreshToken.Validade);
        var resultado = await RenovarAsync(sessao.RefreshToken);

        resultado.Erro.ShouldBe(ErrosDeRefreshToken.Inativo);
        _ambiente.RefreshTokens.Itens.Count.ShouldBe(1);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Token_revogado_pela_saida_e_recusado()
    {
        var (usuario, sessao) = await _ambiente.ComMariaCadastradaAsync();
        _ambiente.Autenticar(usuario);
        await _ambiente.Sair.ExecutarAsync(sessao.RefreshToken, CancellationToken.None);
        _ambiente.UnidadeDeTrabalho.Zerar();

        var resultado = await RenovarAsync(sessao.RefreshToken);

        resultado.Erro.ShouldBe(ErrosDeRefreshToken.Inativo);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }
}
