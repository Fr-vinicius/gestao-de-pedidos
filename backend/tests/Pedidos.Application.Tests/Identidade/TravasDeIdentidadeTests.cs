using Pedidos.Application.Identidade.RegistrarConta;
using Pedidos.Application.Tests.Identidade.Suporte;
using Shouldly;

namespace Pedidos.Application.Tests.Identidade;

/// <summary>
/// Quem disputa o mesmo dado trava a mesma coisa, e antes de ler. A fila em si é do banco, e quem a
/// prova são os testes de concorrência da integração.
/// </summary>
public sealed class TravasDeIdentidadeTests
{
    private readonly AmbienteDeIdentidade _ambiente = new();

    [Fact]
    public async Task Cadastro_e_login_travam_o_mesmo_email()
    {
        var cadastro = new RegistrarContaComando("Loja da Maria", "Maria Souza", " MARIA@Exemplo.com ", AmbienteDeIdentidade.Senha);

        await _ambiente.Registrar.ExecutarAsync(cadastro, CancellationToken.None);
        await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, AmbienteDeIdentidade.Senha);
        await _ambiente.EntrarComAsync("joao@exemplo.com", AmbienteDeIdentidade.Senha);

        _ambiente.Usuarios.EmailsTravados.Select(email => email.Endereco)
            .ShouldBe([AmbienteDeIdentidade.Email, AmbienteDeIdentidade.Email, "joao@exemplo.com"]);
    }

    [Fact]
    public async Task Login_com_email_invalido_nao_trava_nada()
    {
        await _ambiente.EntrarComAsync("sem-arroba", AmbienteDeIdentidade.Senha);

        _ambiente.Usuarios.EmailsTravados.ShouldBeEmpty();
    }

    [Fact]
    public async Task Renovacao_reuso_e_saida_travam_a_sessao_do_token()
    {
        var (usuario, sessao) = await _ambiente.ComMariaCadastradaAsync();
        _ambiente.Autenticar(usuario);
        var outraSessao = (await _ambiente.EntrarComAsync(AmbienteDeIdentidade.Email, AmbienteDeIdentidade.Senha)).Valor;
        var familias = _ambiente.RefreshTokens.Itens.Select(token => token.FamiliaId).ToList();

        var renovada = (await _ambiente.Renovar.ExecutarAsync(sessao.RefreshToken, CancellationToken.None)).Valor;
        await _ambiente.Sair.ExecutarAsync(renovada.RefreshToken, CancellationToken.None);
        await _ambiente.Renovar.ExecutarAsync(sessao.RefreshToken, CancellationToken.None);
        await _ambiente.Renovar.ExecutarAsync(outraSessao.RefreshToken, CancellationToken.None);

        // A primeira sessão três vezes na mesma fila; a outra sessão do mesmo usuário tem a dela.
        _ambiente.RefreshTokens.SessoesTravadas.ShouldBe([familias[0], familias[0], familias[0], familias[1]]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("token-que-ninguem-emitiu")]
    public async Task Token_ausente_ou_desconhecido_nao_trava_nada(string? refreshToken)
    {
        var (usuario, _) = await _ambiente.ComMariaCadastradaAsync();
        _ambiente.Autenticar(usuario);

        await _ambiente.Renovar.ExecutarAsync(refreshToken, CancellationToken.None);
        await _ambiente.Sair.ExecutarAsync(refreshToken, CancellationToken.None);

        _ambiente.RefreshTokens.SessoesTravadas.ShouldBeEmpty();
    }
}
