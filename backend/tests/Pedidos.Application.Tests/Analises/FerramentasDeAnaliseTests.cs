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

    // Cada recusa diz o campo, os valores aceitos e um exemplo: é o que o modelo lê para corrigir a chamada.
    [Theory]
    [InlineData("contar_pedidos", """{"periodo":"hoje","conta_id":"0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90"}""", "Campo conta_id não existe nesta ferramenta. Campos aceitos: periodo, status, de, ate.")]
    [InlineData("contar_pedidos", """{"status":"Pendente"}""", """Campo periodo é obrigatório. Use hoje, ontem, ultimos_7_dias, este_mes, mes_passado, tudo, personalizado. Exemplo: {"periodo":"hoje"}.""")]
    [InlineData("contar_pedidos", """{"periodo":"semana"}""", """Valor inválido em periodo. Use hoje, ontem, ultimos_7_dias, este_mes, mes_passado, tudo, personalizado. Exemplo: {"periodo":"hoje"}.""")]
    [InlineData("contar_pedidos", """{"periodo":"hoje","status":"pendente"}""", """Valor inválido em status. Use Pendente, Processando, Finalizado. Exemplo: {"status":"Pendente"}.""")]
    [InlineData("contar_pedidos", """["hoje"]""", """Argumentos devem ser um objeto JSON. Exemplo: {"periodo":"tudo"}.""")]
    [InlineData("contar_pedidos", """{"periodo":"personalizado"}""", """Período personalizado exige de e ate, no formato AAAA-MM-DD. Exemplo: {"periodo":"personalizado","de":"2026-12-01","ate":"2026-12-15"}. Sem datas, usar outro período, como {"periodo":"tudo"}.""")]
    [InlineData("contar_pedidos", """{"periodo":"personalizado","de":"2026-12-01"}""", """Período personalizado exige de e ate, no formato AAAA-MM-DD. Exemplo: {"periodo":"personalizado","de":"2026-12-01","ate":"2026-12-15"}. Sem datas, usar outro período, como {"periodo":"tudo"}.""")]
    [InlineData("contar_pedidos", """{"periodo":"personalizado","de":"01/12/2026","ate":"2026-12-10"}""", """Valor inválido em de. Use uma data no formato AAAA-MM-DD. Exemplo: {"periodo":"personalizado","de":"2026-12-01","ate":"2026-12-15"}.""")]
    [InlineData("contar_pedidos", """{"periodo":"personalizado","de":"2026-12-10","ate":"2026-12-01"}""", "Data de início depois da data de fim. Enviar de anterior ou igual a ate.")]
    [InlineData("tempo_medio_aprovacao", """{"periodo":"hoje","status":"Finalizado"}""", "Campo status não existe nesta ferramenta. Campos aceitos: periodo, de, ate.")]
    [InlineData("listar_pedidos", """{"periodo":"hoje","limite":"dez"}""", """Valor inválido em limite. Use um número inteiro. Exemplo: {"limite":10}.""")]
    [InlineData("listar_pedidos", """{"periodo":"hoje","ordem":"alfabetica"}""", """Valor inválido em ordem. Use mais_recentes, mais_antigos, maior_valor, menor_valor. Exemplo: {"ordem":"mais_recentes"}.""")]
    [InlineData("ranking_produtos", """{"periodo":"hoje"}""", """Campo criterio é obrigatório. Use quantidade, valor. Exemplo: {"criterio":"quantidade"}.""")]
    [InlineData("apagar_pedidos", """{}""", "Ferramenta apagar_pedidos não existe. Usar uma destas: contar_pedidos, somar_valor_pedidos, tempo_medio_aprovacao, listar_pedidos, ranking_produtos, ranking_clientes.")]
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

    // A falha real de 17/12/2026: o modelo mandou datas junto com "tudo", a ferramenta recusou e ele repetiu
    // a chamada até desistir. Fora do personalizado, o nome do período decide e as datas nem são conferidas.
    [Theory]
    [InlineData("""{"periodo":"tudo","status":"Pendente","de":"2026-01-01","ate":"2026-12-17"}""")]
    [InlineData("""{"periodo":"tudo","status":"Pendente","de":"01/01/2026","ate":"ontem"}""")]
    [InlineData("""{"periodo":"tudo","status":"Pendente","ate":"2026-12-17"}""")]
    public async Task Datas_fora_do_periodo_personalizado_sao_ignoradas(string argumentos)
    {
        var resultado = await ExecutarAsync("contar_pedidos", argumentos);

        resultado.GetRawText().ShouldBe("""{"quantidade":12}""");
        _consulta.StatusPedido.ShouldBe(StatusDoPedido.Pendente);
        _consulta.IntervaloPedido.ShouldBe(Intervalo.Tudo);
    }

    [Fact]
    public async Task Datas_com_periodo_pelo_nome_nao_mudam_o_intervalo_do_nome()
    {
        await ExecutarAsync("somar_valor_pedidos", """{"periodo":"hoje","de":"2026-01-01","ate":"2026-03-01"}""");

        _consulta.IntervaloPedido.ShouldNotBeNull().De.ShouldBe(Hoje);
        _consulta.IntervaloPedido.Ate.ShouldBe(Hoje);
    }

    // Com strict, o opcional declarado antes do obrigatório não chega à ferramenta (visto com a chave em
    // 17/12/2026: o status sumia e vinha um "ate" inventado). Toda ferramenta declara os obrigatórios antes.
    [Fact]
    public void Toda_ferramenta_declara_os_campos_obrigatorios_antes_dos_opcionais()
    {
        foreach (var definicao in _ferramentas.Definicoes)
        {
            var obrigatorios = definicao.Esquema.GetProperty("required").EnumerateArray().Select(campo => campo.GetString() ?? string.Empty).ToList();
            var campos = definicao.Esquema.GetProperty("properties").EnumerateObject().Select(campo => campo.Name).ToList();

            campos.Take(obrigatorios.Count).ShouldBe(obrigatorios, definicao.Nome);
            campos.Skip(obrigatorios.Count).ShouldNotContain(campo => obrigatorios.Contains(campo), definicao.Nome);
        }

        _ferramentas.Definicoes.Single(definicao => definicao.Nome == "contar_pedidos").Esquema.GetProperty("properties")
            .EnumerateObject().Select(campo => campo.Name).ShouldBe(["periodo", "status", "de", "ate"]);
        _ferramentas.Definicoes.Single(definicao => definicao.Nome == "ranking_clientes").Esquema.GetProperty("properties")
            .EnumerateObject().Select(campo => campo.Name).ShouldBe(["periodo", "criterio", "de", "ate", "limite"]);
    }

    // O schema diz ao modelo que as datas só valem no personalizado e como o status sai da pergunta.
    [Fact]
    public void Schema_diz_quando_as_datas_valem_e_como_escolher_o_status()
    {
        var campos = _ferramentas.Definicoes.Single(definicao => definicao.Nome == "contar_pedidos").Esquema.GetProperty("properties");

        campos.GetProperty("de").GetProperty("description").GetString().ShouldBe(
            "Primeiro dia, AAAA-MM-DD. Obrigatório com periodo personalizado; com os outros períodos, ignorado.");
        campos.GetProperty("periodo").GetProperty("description").GetString().ShouldEndWith("Pergunta sem período usa tudo.");
        campos.GetProperty("status").GetProperty("description").GetString().ShouldBe(
            "Contar só os pedidos neste status. Sem status, conta todos. Pergunta sobre pedidos pendentes, em processamento ou finalizados envia Pendente, Processando ou Finalizado.");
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
