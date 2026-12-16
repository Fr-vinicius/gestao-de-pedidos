using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Domain.Tests.Comum;

public sealed class EmailTests
{
    [Theory]
    [InlineData("maria@exemplo.com")]
    [InlineData("maria.souza+pedidos@sub.exemplo.com.br")]
    public void Endereco_no_formato_certo_e_aceito(string endereco)
    {
        Email.Criar(endereco).Valor.Endereco.ShouldBe(endereco);
    }

    [Fact]
    public void Endereco_e_guardado_em_minusculas_e_sem_espacos_nas_pontas()
    {
        Email.Criar("  Maria.Souza@Exemplo.COM ").Valor.Endereco.ShouldBe("maria.souza@exemplo.com");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("maria")]
    [InlineData("maria@")]
    [InlineData("@exemplo.com")]
    [InlineData("maria@exemplo")]
    [InlineData("maria@exemplo.")]
    [InlineData("maria@.com")]
    [InlineData("maria@exemplo..com")]
    [InlineData("maria@@exemplo.com")]
    [InlineData("maria souza@exemplo.com")]
    public void Endereco_fora_do_formato_e_recusado(string? endereco)
    {
        Email.Criar(endereco).Erro.ShouldBe(ErrosDeEmail.Invalido);
    }

    [Fact]
    public void Endereco_acima_do_tamanho_maximo_e_recusado()
    {
        var longo = new string('a', Email.TamanhoMaximo) + "@exemplo.com";

        Email.Criar(longo).Erro.ShouldBe(ErrosDeEmail.Invalido);
    }

    [Fact]
    public void Enderecos_que_so_diferem_em_maiusculas_sao_o_mesmo_email()
    {
        Email.Criar("Maria@Exemplo.com").Valor.ShouldBe(Email.Criar("maria@exemplo.com").Valor);
    }
}
