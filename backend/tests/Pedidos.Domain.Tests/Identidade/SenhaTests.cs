using Pedidos.Domain.Identidade;
using Shouldly;

namespace Pedidos.Domain.Tests.Identidade;

public sealed class SenhaTests
{
    [Theory]
    [InlineData(8)]
    [InlineData(64)]
    [InlineData(128)]
    public void Senha_de_8_a_128_caracteres_e_aceita(int tamanho)
    {
        var texto = new string('a', tamanho);

        Senha.Criar(texto).Valor.Texto.ShouldBe(texto);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(129)]
    public void Senha_fora_do_tamanho_e_recusada(int tamanho)
    {
        Senha.Criar(new string('a', tamanho)).Erro.ShouldBe(ErrosDeSenha.TamanhoInvalido);
    }

    [Fact]
    public void Senha_ausente_e_recusada()
    {
        Senha.Criar(null).Erro.ShouldBe(ErrosDeSenha.TamanhoInvalido);
    }

    [Fact]
    public void Espacos_fazem_parte_da_senha_e_nao_sao_cortados()
    {
        Senha.Criar("  1234  ").Valor.Texto.ShouldBe("  1234  ");
    }

    [Fact]
    public void Mensagem_do_erro_diz_os_limites()
    {
        ErrosDeSenha.TamanhoInvalido.Mensagem.ShouldBe("Senha deve ter de 8 a 128 caracteres.");
    }

    [Fact]
    public void Senha_nunca_aparece_ao_ser_impressa()
    {
        var senha = Senha.Criar("senha-de-teste-1").Valor;

        senha.ToString().ShouldBe("***");
        $"{senha}".ShouldNotContain("senha-de-teste-1");
    }
}
