using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Domain.Tests.Comum;

public sealed class DinheiroTests
{
    [Theory]
    [InlineData("0.01")]
    [InlineData("249.90")]
    [InlineData("1234567.5")]
    [InlineData("9999999999.99")]
    public void Valor_positivo_com_ate_duas_casas_e_aceito(string texto)
    {
        var valor = decimal.Parse(texto, System.Globalization.CultureInfo.InvariantCulture);

        var resultado = Dinheiro.Criar(valor);

        resultado.Sucesso.ShouldBeTrue();
        resultado.Valor.Valor.ShouldBe(valor);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.01")]
    [InlineData("-100")]
    public void Zero_e_negativo_sao_recusados(string texto)
    {
        var resultado = Dinheiro.Criar(decimal.Parse(texto, System.Globalization.CultureInfo.InvariantCulture));

        resultado.Erro.ShouldBe(ErrosDeDinheiro.DeveSerPositivo);
    }

    [Theory]
    [InlineData("10.001")]
    [InlineData("10.999")]
    [InlineData("0.005")]
    public void Mais_de_duas_casas_e_recusado_sem_arredondar(string texto)
    {
        var resultado = Dinheiro.Criar(decimal.Parse(texto, System.Globalization.CultureInfo.InvariantCulture));

        resultado.Erro.ShouldBe(ErrosDeDinheiro.CasasDecimais);
    }

    [Fact]
    public void Valor_acima_do_teto_da_coluna_e_recusado()
    {
        var resultado = Dinheiro.Criar(Dinheiro.Maximo + 0.01m);

        resultado.Erro.ShouldBe(ErrosDeDinheiro.AcimaDoLimite);
    }

    [Fact]
    public void Dois_valores_iguais_sao_o_mesmo_dinheiro_mesmo_com_zeros_a_direita()
    {
        var dezEMeio = Dinheiro.Criar(10.5m).Valor;
        var dezECinquenta = Dinheiro.Criar(10.50m).Valor;

        dezEMeio.ShouldBe(dezECinquenta);
        dezEMeio.GetHashCode().ShouldBe(dezECinquenta.GetHashCode());
    }

    // O decimal lembra quantas casas foram escritas, e o JSON as repete: é o Dinheiro que garante as duas.
    [Theory]
    [InlineData("10", "10.00")]
    [InlineData("10.5", "10.50")]
    [InlineData("10.50", "10.50")]
    [InlineData("0.1", "0.10")]
    [InlineData("9999999999.99", "9999999999.99")]
    public void Valor_guardado_tem_sempre_duas_casas(string informado, string guardado)
    {
        var valor = Dinheiro.Criar(decimal.Parse(informado, System.Globalization.CultureInfo.InvariantCulture)).Valor.Valor;

        valor.Scale.ShouldBe((byte)2);
        valor.ToString(System.Globalization.CultureInfo.InvariantCulture).ShouldBe(guardado);
        System.Text.Json.JsonSerializer.Serialize(valor).ShouldBe(guardado);
    }

    [Fact]
    public void Texto_do_valor_sai_sempre_com_duas_casas_e_ponto()
    {
        Dinheiro.Criar(10.5m).Valor.ToString().ShouldBe("10.50");
    }
}
