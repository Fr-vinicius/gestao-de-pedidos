using Microsoft.Extensions.Time.Testing;
using Pedidos.Application.Analises;
using Pedidos.Application.Analises.Ferramentas;
using Shouldly;

namespace Pedidos.Application.Tests.Analises;

public sealed class CalendarioDeAnaliseTests
{
    // 23h de 17/12 em São Paulo: em UTC já é 18/12, mas "hoje" para a loja ainda é 17/12.
    [Fact]
    public void Hoje_e_o_dia_de_sao_paulo_e_nao_o_do_utc()
    {
        var calendario = CalendarioEm(new DateTimeOffset(2026, 12, 18, 2, 0, 0, TimeSpan.Zero));

        var hoje = calendario.Calcular(PeriodoDeAnalise.Hoje, null, null).Valor;

        hoje.ShouldBe(new Intervalo(
            new DateOnly(2026, 12, 17),
            new DateOnly(2026, 12, 17),
            new DateTimeOffset(2026, 12, 17, 3, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 18, 3, 0, 0, TimeSpan.Zero)));
    }

    [Theory]
    [InlineData(PeriodoDeAnalise.Ontem, "2027-01-09", "2027-01-09")]
    [InlineData(PeriodoDeAnalise.Ultimos7Dias, "2027-01-04", "2027-01-10")]
    [InlineData(PeriodoDeAnalise.EsteMes, "2027-01-01", "2027-01-10")]
    [InlineData(PeriodoDeAnalise.MesPassado, "2026-12-01", "2026-12-31")]
    public void Periodos_pelo_nome_viram_os_dias_de_sao_paulo(PeriodoDeAnalise periodo, string de, string ate)
    {
        var calendario = CalendarioEm(new DateTimeOffset(2027, 1, 10, 15, 0, 0, TimeSpan.Zero));

        var intervalo = calendario.Calcular(periodo, null, null).Valor;

        intervalo.De.ShouldBe(DateOnly.Parse(de));
        intervalo.Ate.ShouldBe(DateOnly.Parse(ate));
        intervalo.Fim.ShouldBe(new DateTimeOffset(DateOnly.Parse(ate).AddDays(1).ToDateTime(new TimeOnly(3, 0)), TimeSpan.Zero));
    }

    [Fact]
    public void Tudo_nao_tem_limite()
    {
        var calendario = CalendarioEm(new DateTimeOffset(2027, 1, 10, 15, 0, 0, TimeSpan.Zero));

        calendario.Calcular(PeriodoDeAnalise.Tudo, null, null).Valor.ShouldBe(Intervalo.Tudo);
    }

    [Fact]
    public void Datas_so_contam_no_personalizado()
    {
        var calendario = CalendarioEm(new DateTimeOffset(2027, 1, 10, 15, 0, 0, TimeSpan.Zero));

        var resultado = calendario.Calcular(PeriodoDeAnalise.Tudo, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));

        resultado.Valor.ShouldBe(Intervalo.Tudo);
    }

    private static CalendarioDeAnalise CalendarioEm(DateTimeOffset agora) => new(new FakeTimeProvider(agora));
}
