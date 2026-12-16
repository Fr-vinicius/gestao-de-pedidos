using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;
using Pedidos.Domain.Tests.Suporte;
using Shouldly;

namespace Pedidos.Domain.Tests.Identidade;

public sealed class UsuarioTests
{
    private const string Hash = "hash-de-teste";

    private static readonly UsuarioId Id = new(Guid.Parse("0193f6a1-0000-7000-8000-000000000001"));

    private static Usuario NovoUsuario() =>
        Usuario.Criar(Id, Dados.Conta, "Maria Souza", Dados.Email(), Hash, Dados.Agora).Valor;

    private static void ErrarSenha(Usuario usuario, int vezes, DateTimeOffset quando)
    {
        for (var tentativa = 0; tentativa < vezes; tentativa++)
        {
            usuario.RegistrarTentativaFalha(quando);
        }
    }

    [Fact]
    public void Usuario_novo_pertence_a_conta_e_nasce_desbloqueado()
    {
        var usuario = NovoUsuario();

        usuario.ContaId.ShouldBe(Dados.Conta);
        usuario.Nome.ShouldBe("Maria Souza");
        usuario.Email.Endereco.ShouldBe("maria@exemplo.com");
        usuario.SenhaHash.ShouldBe(Hash);
        usuario.TentativasFalhas.ShouldBe(0);
        usuario.EstaBloqueado(Dados.Agora).ShouldBeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Usuario_sem_hash_de_senha_e_recusado(string hash)
    {
        Usuario.Criar(Id, Dados.Conta, "Maria Souza", Dados.Email(), hash, Dados.Agora)
            .Erro.ShouldBe(ErrosDeUsuario.SenhaSemHash);
    }

    [Fact]
    public void Usuario_sem_nome_e_recusado()
    {
        Usuario.Criar(Id, Dados.Conta, " ", Dados.Email(), Hash, Dados.Agora)
            .Erro.ShouldBe(ErrosDeNome.Obrigatorio);
    }

    [Fact]
    public void Quatro_senhas_erradas_ainda_nao_bloqueiam()
    {
        var usuario = NovoUsuario();

        ErrarSenha(usuario, vezes: 4, Dados.Agora);

        usuario.TentativasFalhas.ShouldBe(4);
        usuario.EstaBloqueado(Dados.Agora).ShouldBeFalse();
    }

    [Fact]
    public void A_quinta_senha_errada_bloqueia_por_quinze_minutos()
    {
        var usuario = NovoUsuario();

        ErrarSenha(usuario, vezes: Usuario.MaximoDeTentativas, Dados.Agora);

        usuario.BloqueadoAte.ShouldBe(Dados.Agora.AddMinutes(15));
        usuario.EstaBloqueado(Dados.Agora.AddMinutes(14).AddSeconds(59)).ShouldBeTrue();
        usuario.EstaBloqueado(Dados.Agora.AddMinutes(15)).ShouldBeFalse();
    }

    [Fact]
    public void Tentativa_durante_o_bloqueio_nao_estende_o_prazo()
    {
        var usuario = NovoUsuario();
        ErrarSenha(usuario, vezes: Usuario.MaximoDeTentativas, Dados.Agora);

        usuario.RegistrarTentativaFalha(Dados.Agora.AddMinutes(10));

        usuario.BloqueadoAte.ShouldBe(Dados.Agora.AddMinutes(15));
        usuario.TentativasFalhas.ShouldBe(Usuario.MaximoDeTentativas);
    }

    [Fact]
    public void Depois_do_bloqueio_vencer_a_contagem_recomeca()
    {
        var usuario = NovoUsuario();
        ErrarSenha(usuario, vezes: Usuario.MaximoDeTentativas, Dados.Agora);
        var depoisDoBloqueio = Dados.Agora.AddMinutes(16);

        usuario.RegistrarTentativaFalha(depoisDoBloqueio);

        usuario.TentativasFalhas.ShouldBe(1);
        usuario.EstaBloqueado(depoisDoBloqueio).ShouldBeFalse();
    }

    [Fact]
    public void Login_bem_sucedido_zera_a_contagem()
    {
        var usuario = NovoUsuario();
        ErrarSenha(usuario, vezes: 3, Dados.Agora);

        usuario.RegistrarLoginBemSucedido();

        usuario.TentativasFalhas.ShouldBe(0);
        usuario.BloqueadoAte.ShouldBeNull();
    }
}
