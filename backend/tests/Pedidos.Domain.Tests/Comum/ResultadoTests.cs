using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Domain.Tests.Comum;

public sealed class ResultadoTests
{
    private static readonly ErroDeDominio Erro = ErroDeDominio.RegraDeNegocio("teste.erro", "Erro de teste.");

    [Fact]
    public void Sucesso_carrega_o_valor_e_nenhum_erro()
    {
        var resultado = Resultado.Ok(42);

        resultado.Sucesso.ShouldBeTrue();
        resultado.Falhou.ShouldBeFalse();
        resultado.Erro.ShouldBeNull();
        resultado.Valor.ShouldBe(42);
    }

    [Fact]
    public void Falha_carrega_o_erro()
    {
        var resultado = Resultado.Falha<int>(Erro);

        resultado.Falhou.ShouldBeTrue();
        resultado.Sucesso.ShouldBeFalse();
        resultado.Erro.ShouldBe(Erro);
    }

    [Fact]
    public void Ler_o_valor_de_uma_falha_lanca_excecao_com_o_codigo_do_erro()
    {
        var resultado = Resultado.Falha<string>(Erro);

        var excecao = Should.Throw<InvalidOperationException>(() => resultado.Valor);

        excecao.Message.ShouldContain("teste.erro");
    }

    [Fact]
    public void Erro_vira_resultado_em_falha_por_conversao()
    {
        Resultado<string> resultado = Erro;

        resultado.Erro.ShouldBe(Erro);
    }

    [Fact]
    public void Resultado_sem_valor_distingue_sucesso_de_falha()
    {
        Resultado.Ok().Sucesso.ShouldBeTrue();
        Resultado.Falha(Erro).Erro.ShouldBe(Erro);
    }
}
