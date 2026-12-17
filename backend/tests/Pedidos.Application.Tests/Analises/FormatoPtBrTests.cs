using Pedidos.Application.Analises.Ferramentas;
using Shouldly;

namespace Pedidos.Application.Tests.Analises;

public sealed class FormatoPtBrTests
{
    [Theory]
    [InlineData("2874.3", "R$ 2.874,30")]
    [InlineData("0", "R$ 0,00")]
    [InlineData("1234567.89", "R$ 1.234.567,89")]
    public void Moeda_sai_em_reais_com_separadores_do_brasil(string valor, string esperado)
    {
        FormatoPtBr.Moeda(decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture)).ShouldBe(esperado);
    }

    [Theory]
    [InlineData(0.4, "0 s")]
    [InlineData(45, "45 s")]
    [InlineData(240, "4 min")]
    [InlineData(252, "4 min 12 s")]
    [InlineData(7500, "2 h 5 min")]
    [InlineData(93784, "1 d 2 h")]
    public void Duracao_mostra_as_duas_maiores_unidades_sem_as_que_sao_zero(double segundos, string esperado)
    {
        FormatoPtBr.Duracao(segundos).ShouldBe(esperado);
    }

    [Fact]
    public void Data_e_hora_saem_no_fuso_de_sao_paulo()
    {
        FormatoPtBr.DataEHora(new DateTimeOffset(2026, 12, 17, 14, 32, 5, TimeSpan.Zero)).ShouldBe("17/12/26 11:32");
    }
}
