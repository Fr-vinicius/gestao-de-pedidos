using Pedidos.Application.Identidade;
using Pedidos.Application.Identidade.RegistrarConta;
using Pedidos.Application.Tests.Identidade.Suporte;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;
using Shouldly;

namespace Pedidos.Application.Tests.Identidade;

public sealed class RegistrarContaHandlerTests
{
    private readonly AmbienteDeIdentidade _ambiente = new();

    private static RegistrarContaComando Comando(
        string? nomeDaConta = "Loja da Maria",
        string? nome = "Maria Souza",
        string? email = AmbienteDeIdentidade.Email,
        string? senha = AmbienteDeIdentidade.Senha) =>
        new(nomeDaConta, nome, email, senha);

    [Fact]
    public async Task Cadastro_cria_a_conta_e_o_primeiro_usuario_dela()
    {
        var resultado = await _ambiente.Registrar.ExecutarAsync(Comando(email: "  Maria@Exemplo.com "), CancellationToken.None);

        resultado.Sucesso.ShouldBeTrue();

        var conta = _ambiente.Contas.Itens.ShouldHaveSingleItem();
        conta.Nome.ShouldBe("Loja da Maria");
        conta.CriadaEm.ShouldBe(AmbienteDeIdentidade.Agora);

        var usuario = _ambiente.Usuarios.Itens.ShouldHaveSingleItem();
        usuario.ContaId.ShouldBe(conta.Id);
        usuario.Nome.ShouldBe("Maria Souza");
        usuario.Email.Endereco.ShouldBe("maria@exemplo.com");
        usuario.CriadoEm.ShouldBe(AmbienteDeIdentidade.Agora);

        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
    }

    [Fact]
    public async Task Cadastro_guarda_so_o_hash_da_senha()
    {
        await _ambiente.Registrar.ExecutarAsync(Comando(), CancellationToken.None);

        var usuario = _ambiente.Usuarios.Itens.ShouldHaveSingleItem();
        usuario.SenhaHash.ShouldBe(HashDeSenhaFalso.HashDe(AmbienteDeIdentidade.Senha));
        usuario.SenhaHash.ShouldNotBe(AmbienteDeIdentidade.Senha);
    }

    [Fact]
    public async Task Cadastro_ja_abre_a_sessao()
    {
        var resultado = await _ambiente.Registrar.ExecutarAsync(Comando(), CancellationToken.None);

        var sessao = resultado.Valor;
        var usuario = _ambiente.Usuarios.Itens.ShouldHaveSingleItem();
        sessao.AccessToken.ShouldBe($"access-1-de-{usuario.Id}");
        sessao.AccessTokenExpiraEm.ShouldBe(AmbienteDeIdentidade.Agora + AccessToken.Validade);
        sessao.RefreshToken.ShouldBe("refresh-1");
        sessao.RefreshTokenExpiraEm.ShouldBe(AmbienteDeIdentidade.Agora + RefreshToken.Validade);

        // No repositório fica o hash, nunca o token que foi para o navegador.
        var refreshToken = _ambiente.RefreshTokens.Itens.ShouldHaveSingleItem();
        refreshToken.UsuarioId.ShouldBe(usuario.Id);
        refreshToken.TokenHash.ShouldBe(_ambiente.Emissor.HashDoRefreshToken("refresh-1"));
        refreshToken.EstaAtivo(AmbienteDeIdentidade.Agora).ShouldBeTrue();
    }

    [Fact]
    public async Task Email_ja_cadastrado_e_conflito_e_nada_e_gravado()
    {
        await _ambiente.ComMariaCadastradaAsync();

        var resultado = await _ambiente.Registrar.ExecutarAsync(
            Comando(nomeDaConta: "Outra loja", email: "MARIA@exemplo.com"),
            CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeUsuario.EmailJaCadastrado);
        _ambiente.Contas.Itens.Count.ShouldBe(1);
        _ambiente.Usuarios.Itens.Count.ShouldBe(1);
        _ambiente.RefreshTokens.Itens.Count.ShouldBe(1);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    public static TheoryData<RegistrarContaComando, ErroDeDominio> CadastrosInvalidos => new()
    {
        { Comando(email: "sem-arroba"), ErrosDeEmail.Invalido },
        { Comando(email: null), ErrosDeEmail.Invalido },
        { Comando(senha: "1234567"), ErrosDeSenha.TamanhoInvalido },
        { Comando(senha: new string('a', 129)), ErrosDeSenha.TamanhoInvalido },
        { Comando(senha: null), ErrosDeSenha.TamanhoInvalido },
        { Comando(nomeDaConta: "  "), ErrosDeNome.Obrigatorio },
        { Comando(nomeDaConta: new string('a', 121)), ErrosDeNome.MuitoLongo },
        { Comando(nome: null), ErrosDeNome.Obrigatorio },
    };

    [Theory]
    [MemberData(nameof(CadastrosInvalidos))]
    public async Task Dado_invalido_e_recusado_e_nada_e_gravado(RegistrarContaComando comando, ErroDeDominio erroEsperado)
    {
        var resultado = await _ambiente.Registrar.ExecutarAsync(comando, CancellationToken.None);

        resultado.Erro.ShouldBe(erroEsperado);
        _ambiente.Contas.Itens.ShouldBeEmpty();
        _ambiente.Usuarios.Itens.ShouldBeEmpty();
        _ambiente.RefreshTokens.Itens.ShouldBeEmpty();
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }
}
