using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using Pedidos.Application.Analises;
using Pedidos.Application.Analises.Ferramentas;
using Pedidos.Application.Tests.Analises.Suporte;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;
using Shouldly;

namespace Pedidos.Application.Tests.Analises;

/// <summary>
/// Cada ferramenta confere o argumento contra o próprio schema, corta os limites no servidor e devolve os
/// valores já formatados. O relógio está em 17/12/2026 11:32 de São Paulo (14:32 UTC).
/// </summary>
public sealed class FerramentasDeAnaliseTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 17);

    private readonly ConsultaDeAnalisesFalsa _consulta = new();
    private readonly FerramentasDeAnalise _ferramentas;

    public FerramentasDeAnaliseTests() =>
        _ferramentas = new FerramentasDeAnalise(_consulta, new FakeTimeProvider(new DateTimeOffset(2026, 12, 17, 14, 32, 5, TimeSpan.Zero)));

    [Fact]
    public void Nenhuma_ferramenta_aceita_conta_e_todas_tem_schema_estrito_com_periodo_obrigatorio()
    {
        _ferramentas.Definicoes.Count.ShouldBe(6);
        foreach (var definicao in _ferramentas.Definicoes)
        {
            var esquema = definicao.Esquema;
            esquema.GetProperty("type").GetString().ShouldBe("object");
            esquema.GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
            esquema.GetProperty("required").EnumerateArray().Select(campo => campo.GetString()).ShouldContain("periodo");
            esquema.GetProperty("properties").EnumerateObject().ShouldNotContain(campo => campo.Name.Contains("conta"));
        }
    }

    [Fact]
    public async Task Contar_pedidos_de_hoje_usa_o_dia_de_sao_paulo()
    {
        var resultado = await ExecutarAsync("contar_pedidos", """{"periodo":"hoje","status":"Pendente"}""");

        resultado.GetRawText().ShouldBe("""{"quantidade":12}""");
        _consulta.StatusPedido.ShouldBe(StatusDoPedido.Pendente);
        _consulta.IntervaloPedido.ShouldBe(new Intervalo(
            Hoje,
            Hoje,
            new DateTimeOffset(2026, 12, 17, 3, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 18, 3, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public async Task Somar_valor_devolve_o_total_com_duas_casas_e_formatado_em_reais()
    {
        var resultado = await ExecutarAsync("somar_valor_pedidos", """{"periodo":"este_mes","status":"Finalizado"}""");

        resultado.GetRawText().ShouldBe("""{"total":2874.30,"total_formatado":"R$ 2.874,30"}""");
        _consulta.IntervaloPedido.ShouldNotBeNull().De.ShouldBe(new DateOnly(2026, 12, 1));
        _consulta.IntervaloPedido.Ate.ShouldBe(Hoje);
    }

    [Fact]
    public async Task Somar_sem_pedido_devolve_zero_com_duas_casas()
    {
        _consulta.Total = 0m;

        var resultado = await ExecutarAsync("somar_valor_pedidos", """{"periodo":"tudo"}""");

        resultado.GetRawText().ShouldBe("""{"total":0.00,"total_formatado":"R$ 0,00"}""");
        _consulta.IntervaloPedido.ShouldBe(Intervalo.Tudo);
    }

    [Fact]
    public async Task Tempo_medio_de_aprovacao_vem_em_segundos_e_formatado()
    {
        var resultado = await ExecutarAsync("tempo_medio_aprovacao", """{"periodo":"ultimos_7_dias"}""");

        resultado.GetRawText().ShouldBe("""{"media_segundos":252,"media_formatada":"4 min 12 s","quantidade":4}""");
        _consulta.IntervaloPedido.ShouldNotBeNull().De.ShouldBe(new DateOnly(2026, 12, 11));
    }

    [Fact]
    public async Task Tempo_medio_sem_pedido_finalizado_nao_tem_media()
    {
        _consulta.Aprovacao = new TempoDeAprovacao(null, 0);

        var resultado = await ExecutarAsync("tempo_medio_aprovacao", """{"periodo":"hoje"}""");

        resultado.GetRawText().ShouldBe("""{"media_segundos":null,"media_formatada":null,"quantidade":0}""");
    }

    [Fact]
    public async Task Listar_pedidos_devolve_os_pedidos_resumidos_e_formatados()
    {
        var resultado = await ExecutarAsync("listar_pedidos", """{"periodo":"hoje"}""");

        resultado.GetRawText().ShouldBe(
            """{"pedidos":[{"id":"0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90","cliente":"Maria Souza","produto":"Curso de Excel","valor":249.90,"valor_formatado":"R$ 249,90","status":"Finalizado","criado_em":"17/12/26 11:32"}]}""");
        _consulta.OrdemPedida.ShouldBe(OrdemDaLista.MaisRecentes);
        _consulta.LimitePedido.ShouldBe(ListaDePedidos.LimitePadrao);
    }

    [Theory]
    [InlineData(50, 20)]
    [InlineData(20, 20)]
    [InlineData(0, 1)]
    [InlineData(-3, 1)]
    public async Task Limite_da_lista_e_cortado_no_servidor(int pedido, int usado)
    {
        await ExecutarAsync("listar_pedidos", $$"""{"periodo":"hoje","ordem":"maior_valor","limite":{{pedido}}}""");

        _consulta.LimitePedido.ShouldBe(usado);
        _consulta.OrdemPedida.ShouldBe(OrdemDaLista.MaiorValor);
    }

    [Theory]
    [InlineData("ranking_produtos", "produtos", "Curso de Excel")]
    [InlineData("ranking_clientes", "clientes", "Maria Souza")]
    public async Task Ranking_corta_o_limite_em_10_e_devolve_quantidade_e_valor(string ferramenta, string itens, string nome)
    {
        var resultado = await ExecutarAsync(ferramenta, """{"periodo":"mes_passado","criterio":"valor","limite":30}""");

        resultado.GetRawText().ShouldBe($$"""{"{{itens}}":[{"nome":"{{nome}}","quantidade":3,"valor":749.70,"valor_formatado":"R$ 749,70"}]}""");
        _consulta.LimitePedido.ShouldBe(RankingDeCadastros.LimiteMaximo);
        _consulta.CriterioPedido.ShouldBe(CriterioDoRanking.Valor);
        _consulta.IntervaloPedido.ShouldNotBeNull().De.ShouldBe(new DateOnly(2026, 11, 1));
        _consulta.IntervaloPedido.Ate.ShouldBe(new DateOnly(2026, 11, 30));
    }

    [Theory]
    [InlineData("contar_pedidos", """{"periodo":"hoje","conta_id":"0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90"}""", "Campo conta_id não existe nesta ferramenta.")]
    [InlineData("contar_pedidos", """{"status":"Pendente"}""", "Campo periodo é obrigatório.")]
    [InlineData("contar_pedidos", """{"periodo":"semana"}""", "Valor inválido em periodo. Use hoje, ontem, ultimos_7_dias, este_mes, mes_passado, tudo, personalizado.")]
    [InlineData("contar_pedidos", """{"periodo":"hoje","status":"pendente"}""", "Valor inválido em status. Use Pendente, Processando, Finalizado.")]
    [InlineData("contar_pedidos", """["hoje"]""", "Argumentos devem ser um objeto JSON.")]
    [InlineData("contar_pedidos", """{"periodo":"hoje","de":"2026-12-01"}""", "Campos de e ate só valem com o período personalizado.")]
    [InlineData("contar_pedidos", """{"periodo":"personalizado","de":"2026-12-01"}""", "Período personalizado exige de e ate, no formato AAAA-MM-DD.")]
    [InlineData("contar_pedidos", """{"periodo":"personalizado","de":"01/12/2026","ate":"2026-12-10"}""", "Valor inválido em de. Use uma data no formato AAAA-MM-DD.")]
    [InlineData("contar_pedidos", """{"periodo":"personalizado","de":"2026-12-10","ate":"2026-12-01"}""", "Data de início depois da data de fim. Enviar de anterior ou igual a ate.")]
    [InlineData("tempo_medio_aprovacao", """{"periodo":"hoje","status":"Finalizado"}""", "Campo status não existe nesta ferramenta.")]
    [InlineData("listar_pedidos", """{"periodo":"hoje","limite":"dez"}""", "Valor inválido em limite. Use um número inteiro.")]
    [InlineData("listar_pedidos", """{"periodo":"hoje","ordem":"alfabetica"}""", "Valor inválido em ordem. Use mais_recentes, mais_antigos, maior_valor, menor_valor.")]
    [InlineData("ranking_produtos", """{"periodo":"hoje"}""", "Campo criterio é obrigatório.")]
    [InlineData("apagar_pedidos", """{}""", "Ferramenta apagar_pedidos não existe.")]
    public async Task Argumento_invalido_e_recusado_sem_consultar(string ferramenta, string argumentos, string mensagem)
    {
        var resultado = await _ferramentas.ExecutarAsync(
            new PedidoDeFerramenta("ferramenta_1", ferramenta, JsonSerializer.Deserialize<JsonElement>(argumentos)),
            CancellationToken.None);

        resultado.Erro.ShouldNotBeNull().Mensagem.ShouldBe(mensagem);
        resultado.Erro.Tipo.ShouldBe(TipoDeErro.Validacao);
        _consulta.IntervaloPedido.ShouldBeNull();
    }

    [Fact]
    public async Task Campo_opcional_nulo_vale_como_ausente()
    {
        await ExecutarAsync("contar_pedidos", """{"periodo":"tudo","status":null,"de":null,"ate":null}""");

        _consulta.StatusPedido.ShouldBeNull();
        _consulta.IntervaloPedido.ShouldBe(Intervalo.Tudo);
    }

    [Fact]
    public async Task Periodo_personalizado_que_passa_de_hoje_termina_hoje()
    {
        await ExecutarAsync("contar_pedidos", """{"periodo":"personalizado","de":"2026-12-10","ate":"2027-03-01"}""");

        _consulta.IntervaloPedido.ShouldBe(new Intervalo(
            new DateOnly(2026, 12, 10),
            Hoje,
            new DateTimeOffset(2026, 12, 10, 3, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 18, 3, 0, 0, TimeSpan.Zero)));
    }

    private async Task<JsonElement> ExecutarAsync(string ferramenta, string argumentos)
    {
        var resultado = await _ferramentas.ExecutarAsync(
            new PedidoDeFerramenta("ferramenta_1", ferramenta, JsonSerializer.Deserialize<JsonElement>(argumentos)),
            CancellationToken.None);

        resultado.Sucesso.ShouldBeTrue(resultado.Erro?.Mensagem);
        return resultado.Valor;
    }
}
