using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using Pedidos.Application.Analises;
using Pedidos.Application.Analises.Ferramentas;
using Pedidos.Application.Analises.ResponderPergunta;
using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Analises.Suporte;
using Pedidos.Application.Tests.Suporte;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;
using static Pedidos.IntegrationTests.Suporte.PassoDoRoteiro;

namespace Pedidos.Application.Tests.Analises;

public sealed class ResponderPerguntaHandlerTests
{
    private const string Pergunta = "Quantos pedidos temos hoje?";

    private readonly FakeTimeProvider _relogio = new(new DateTimeOffset(2026, 12, 17, 14, 32, 5, TimeSpan.Zero));
    private readonly SessaoFalsa _sessao = new() { ContaId = new ContaId(Guid.CreateVersion7()) };
    private readonly ConsultaDeAnalisesFalsa _consulta = new();
    private readonly ModeloDeRoteiro _modelo;

    public ResponderPerguntaHandlerTests() => _modelo = new ModeloDeRoteiro(_relogio);

    [Fact]
    public async Task Pergunta_vai_ao_modelo_com_as_instrucoes_fixas_e_as_seis_ferramentas()
    {
        _modelo.Quando(Pergunta, Responder("Hoje foram criados 12 pedidos."));

        var resultado = await PerguntarAsync($"  {Pergunta} ");

        resultado.Valor.Texto.ShouldBe("Hoje foram criados 12 pedidos.");
        resultado.Valor.Consultas.ShouldBeEmpty();
        var instrucoes = _modelo.Conversas.ShouldHaveSingleItem().Instrucoes;
        instrucoes.Pergunta.ShouldBe(Pergunta);
        instrucoes.Sistema.ShouldBe(PromptDoSistema.Texto);
        instrucoes.Contexto.ShouldBe("Hoje é 17/12/2026 (quinta-feira), fuso America/Sao_Paulo.");
        instrucoes.Ferramentas.Select(ferramenta => ferramenta.Nome).ShouldBe(
        [
            "contar_pedidos", "somar_valor_pedidos", "tempo_medio_aprovacao", "listar_pedidos", "ranking_produtos", "ranking_clientes",
        ]);
    }

    [Fact]
    public async Task Ferramenta_pedida_roda_e_o_resultado_volta_ao_modelo_que_responde_com_o_numero()
    {
        _modelo.Quando(
            Pergunta,
            PedirFerramentas(("contar_pedidos", new { periodo = "hoje" })),
            Responder(resultados => $"Hoje foram criados {resultados[0].GetProperty("quantidade").GetInt32()} pedidos."));

        var resultado = await PerguntarAsync();

        resultado.Valor.Texto.ShouldBe("Hoje foram criados 12 pedidos.");
        resultado.Valor.Voltas.ShouldBe(2);
        resultado.Valor.Uso.ShouldBe(new UsoDeTokens(2000, 100));
        var consulta = resultado.Valor.Consultas.ShouldHaveSingleItem();
        consulta.Ferramenta.ShouldBe("contar_pedidos");
        consulta.Argumentos.GetRawText().ShouldBe("""{"periodo":"hoje"}""");
        consulta.Resultado.GetRawText().ShouldBe("""{"quantidade":12}""");

        var recebido = _modelo.Conversas.Single().Voltas[1].Recebido.ShouldHaveSingleItem();
        recebido.ShouldBe(new ResultadoDeFerramenta("ferramenta_1_1", """{"quantidade":12}""", ComErro: false));
    }

    [Fact]
    public async Task Todas_as_ferramentas_de_uma_volta_voltam_juntas_numa_mensagem_so()
    {
        _modelo.Quando(
            Pergunta,
            PedirFerramentas(("contar_pedidos", new { periodo = "hoje" }), ("somar_valor_pedidos", new { periodo = "hoje" })),
            Responder("Hoje foram criados 12 pedidos, somando R$ 2.874,30."));

        var resultado = await PerguntarAsync();

        resultado.Valor.Consultas.Select(consulta => consulta.Ferramenta).ShouldBe(["contar_pedidos", "somar_valor_pedidos"]);
        var voltas = _modelo.Conversas.Single().Voltas;
        voltas.Count.ShouldBe(2);
        voltas[0].Recebido.ShouldBeEmpty();
        voltas[1].Recebido.Select(recebido => recebido.Id).ShouldBe(["ferramenta_1_1", "ferramenta_1_2"]);
    }

    [Fact]
    public async Task Argumento_invalido_volta_ao_modelo_como_erro_e_nao_entra_nas_consultas()
    {
        _modelo.Quando(
            Pergunta,
            PedirFerramentas(("contar_pedidos", new { periodo = "hoje", conta_id = Guid.CreateVersion7() })),
            Responder("Sem dados."));

        var resultado = await PerguntarAsync();

        resultado.Valor.Consultas.ShouldBeEmpty();
        _consulta.IntervaloPedido.ShouldBeNull();
        var recebido = _modelo.Conversas.Single().Voltas[1].Recebido.ShouldHaveSingleItem();
        recebido.ComErro.ShouldBeTrue();
        recebido.Conteudo.ShouldBe("""{"erro":"Campo conta_id não existe nesta ferramenta. Campos aceitos: periodo, status, de, ate."}""");
    }

    [Fact]
    public async Task Ferramenta_que_nao_existe_volta_ao_modelo_como_erro()
    {
        _modelo.Quando(Pergunta, PedirFerramentas(("apagar_pedidos", new { })), Responder("Sem dados."));

        await PerguntarAsync();

        var recebido = _modelo.Conversas.Single().Voltas[1].Recebido.ShouldHaveSingleItem();
        recebido.ComErro.ShouldBeTrue();
        recebido.Conteudo.ShouldStartWith("""{"erro":"Ferramenta apagar_pedidos não existe. Usar uma destas: contar_pedidos,""");
    }

    // A falha real de 17/12/2026: "tudo" com datas e o status. As datas são ignoradas e o número volta.
    [Fact]
    public async Task Periodo_tudo_com_datas_e_status_responde_com_o_numero()
    {
        _modelo.Quando(
            Pergunta,
            PedirFerramentas(("contar_pedidos", new { periodo = "tudo", status = "Pendente", de = "2026-01-01", ate = "2026-12-17" })),
            Responder(resultados => $"Há {resultados[0].GetProperty("quantidade").GetInt32()} pedidos pendentes."));

        var resultado = await PerguntarAsync();

        resultado.Valor.Texto.ShouldBe("Há 12 pedidos pendentes.");
        resultado.Valor.Consultas.ShouldHaveSingleItem().Ferramenta.ShouldBe("contar_pedidos");
        _consulta.StatusPedido.ShouldBe(StatusDoPedido.Pendente);
        _consulta.IntervaloPedido.ShouldBe(Intervalo.Tudo);
    }

    // Repetir a chamada recusada não roda a ferramenta de novo: volta o mesmo erro, dizendo que é repetição.
    // A comparação é do JSON, e não do texto: a ordem dos campos não muda nada.
    [Fact]
    public async Task Chamada_igual_a_uma_recusada_volta_o_erro_que_ensina_sem_executar()
    {
        _modelo.Quando(
            Pergunta,
            PedirFerramentas(("contar_pedidos", new { periodo = "personalizado", status = "Pendente" })),
            PedirFerramentas(("contar_pedidos", new { status = "Pendente", periodo = "personalizado" })),
            PedirFerramentas(("contar_pedidos", new { periodo = "tudo", status = "Pendente" })),
            Responder(resultados => $"Há {resultados[0].GetProperty("quantidade").GetInt32()} pedidos pendentes."));

        var resultado = await PerguntarAsync();

        resultado.Valor.Texto.ShouldBe("Há 12 pedidos pendentes.");
        resultado.Valor.Voltas.ShouldBe(4);
        var voltas = _modelo.Conversas.Single().Voltas;
        var recusa = voltas[1].Recebido.ShouldHaveSingleItem();
        recusa.ComErro.ShouldBeTrue();
        recusa.Conteudo.ShouldBe(
            """{"erro":"Período personalizado exige de e ate, no formato AAAA-MM-DD. Exemplo: {\"periodo\":\"personalizado\",\"de\":\"2026-12-01\",\"ate\":\"2026-12-15\"}. Sem datas, usar outro período, como {\"periodo\":\"tudo\"}."}""");
        var repetida = voltas[2].Recebido.ShouldHaveSingleItem();
        repetida.ComErro.ShouldBeTrue();
        repetida.Conteudo.ShouldStartWith("""{"erro":"Chamada igual a uma já recusada nesta pergunta, não executada. Período personalizado exige de e ate""");
        repetida.Conteudo.ShouldEndWith("""Corrigir os argumentos antes de chamar de novo."}""");
        voltas[3].Recebido.ShouldHaveSingleItem().ComErro.ShouldBeFalse();
    }

    // 23h de 17/12 em São Paulo já é 18/12 em UTC: a data que o modelo recebe é a da loja.
    [Fact]
    public async Task A_data_de_hoje_e_a_de_sao_paulo_pelo_relogio_injetado()
    {
        _relogio.SetUtcNow(new DateTimeOffset(2026, 12, 18, 2, 0, 0, TimeSpan.Zero));
        _modelo.Quando(Pergunta, Responder("Hoje foram criados 12 pedidos."));

        await PerguntarAsync();

        _modelo.Conversas.Single().Instrucoes.Contexto.ShouldBe("Hoje é 17/12/2026 (quinta-feira), fuso America/Sao_Paulo.");
    }

    // A mesma consulta pedida de novo não vai ao banco: volta o resultado anterior com a nota de repetição,
    // e as consultas da resposta não a repetem.
    [Fact]
    public async Task Chamada_igual_a_uma_ja_feita_repete_o_resultado_sem_consultar_de_novo()
    {
        _modelo.Quando(
            Pergunta,
            PedirFerramentas(("somar_valor_pedidos", new { periodo = "este_mes", status = "Finalizado" })),
            PedirFerramentas(("somar_valor_pedidos", new { status = "Finalizado", periodo = "este_mes" })),
            Responder(resultados => $"Os finalizados somam {resultados[0].GetProperty("total_formatado").GetString()}."));

        var resultado = await PerguntarAsync();

        resultado.Valor.Texto.ShouldBe("Os finalizados somam R$ 2.874,30.");
        resultado.Valor.Voltas.ShouldBe(3);
        resultado.Valor.Consultas.ShouldHaveSingleItem();
        _consulta.Leituras.ShouldBe(1);
        var repetida = _modelo.Conversas.Single().Voltas[2].Recebido.ShouldHaveSingleItem();
        repetida.ComErro.ShouldBeFalse();
        repetida.Conteudo.ShouldBe(
            """{"nota":"Mesma consulta já feita nesta pergunta; resultado anterior repetido.","total":2874.30,"total_formatado":"R$ 2.874,30"}""");
    }

    [Fact]
    public async Task Modelo_que_repete_a_chamada_recusada_para_no_limite_de_rodadas()
    {
        _modelo.Quando(Pergunta, PedirFerramentas(("contar_pedidos", new { periodo = "semana" })));

        var resultado = await PerguntarAsync();

        resultado.Erro.ShouldBe(ErrosDePerguntas.LimiteDeConsultas);
        var recebidos = _modelo.Conversas.Single().Voltas.SelectMany(volta => volta.Recebido).ToList();
        recebidos.Count.ShouldBe(ResponderPerguntaHandler.MaximoDeRodadas);
        recebidos.Skip(1).ShouldAllBe(recebido => recebido.Conteudo.Contains("Chamada igual a uma já recusada"));
    }

    [Fact]
    public async Task Modelo_que_nunca_para_de_pedir_ferramenta_para_depois_de_8_rodadas()
    {
        _modelo.Quando(Pergunta, PedirFerramentas(("contar_pedidos", new { periodo = "hoje" })));

        var resultado = await PerguntarAsync();

        resultado.Erro.ShouldBe(ErrosDePerguntas.LimiteDeConsultas);
        var voltas = _modelo.Conversas.Single().Voltas;
        voltas.Count.ShouldBe(ResponderPerguntaHandler.MaximoDeRodadas + 1);
        voltas.Count(volta => volta.Recebido.Count > 0).ShouldBe(ResponderPerguntaHandler.MaximoDeRodadas);
        _consulta.Leituras.ShouldBe(1, "a mesma consulta repetida conta no limite, mas só vai ao banco uma vez.");
    }

    [Fact]
    public async Task Cada_volta_recebe_o_que_sobra_dos_20_segundos()
    {
        _modelo.Quando(
            Pergunta,
            PedirFerramentas(("contar_pedidos", new { periodo = "hoje" })).Demorando(TimeSpan.FromSeconds(15)),
            Responder("Hoje foram criados 12 pedidos."));

        await PerguntarAsync();

        _modelo.Conversas.Single().Voltas.Select(volta => volta.Prazo).ShouldBe([TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(5)]);
    }

    [Fact]
    public async Task Tempo_esgotado_encerra_a_pergunta_sem_nova_chamada()
    {
        _modelo.Quando(
            Pergunta,
            PedirFerramentas(("contar_pedidos", new { periodo = "hoje" })).Demorando(TimeSpan.FromSeconds(20)),
            Responder("Hoje foram criados 12 pedidos."));

        var resultado = await PerguntarAsync();

        resultado.Erro.ShouldBe(ErrosDePerguntas.TempoEsgotado);
        _modelo.Conversas.Single().Voltas.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Recusa_do_provedor_recebe_a_resposta_fixa_com_exemplos()
    {
        _modelo.Quando(Pergunta, Recusar());

        var resultado = await PerguntarAsync();

        resultado.Valor.Texto.ShouldBe("Pergunta fora do escopo dos pedidos. Exemplos: pedidos de hoje, valor finalizado no mês.");
    }

    [Fact]
    public async Task Resposta_vazia_recebe_a_resposta_fixa()
    {
        _modelo.Quando(Pergunta, Responder("   "));

        var resultado = await PerguntarAsync();

        resultado.Valor.Texto.ShouldBe(PromptDoSistema.ForaDoEscopo);
    }

    [Fact]
    public async Task Resposta_cortada_no_limite_de_tokens_nao_e_devolvida()
    {
        _modelo.Quando(Pergunta, Cortar());

        var resultado = await PerguntarAsync();

        resultado.Erro.ShouldBe(ErrosDePerguntas.RespostaIncompleta);
    }

    [Fact]
    public async Task Falha_do_provedor_encerra_a_pergunta_com_o_erro_dele()
    {
        _modelo.Quando(
            Pergunta,
            PedirFerramentas(("contar_pedidos", new { periodo = "hoje" })),
            Falhar(ErrosDePerguntas.ProvedorIndisponivel));

        var resultado = await PerguntarAsync();

        resultado.Erro.ShouldBe(ErrosDePerguntas.ProvedorIndisponivel);
    }

    [Fact]
    public async Task Sem_chave_do_provedor_o_modulo_esta_desligado()
    {
        var handler = new ResponderPerguntaHandler(_sessao, new ModeloDesligado(), new FerramentasDeAnalise(_consulta, _relogio), _relogio);

        var resultado = await handler.ExecutarAsync(new ResponderPerguntaComando(Pergunta), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDePerguntas.Desativado);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_nada_vai_ao_modelo()
    {
        _sessao.ContaId = null;

        var resultado = await PerguntarAsync();

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
        _modelo.Conversas.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null, "pergunta.obrigatoria")]
    [InlineData("   ", "pergunta.obrigatoria")]
    public async Task Pergunta_vazia_e_recusada_sem_ir_ao_modelo(string? pergunta, string codigo)
    {
        var resultado = await PerguntarAsync(pergunta);

        resultado.Erro.ShouldNotBeNull().Codigo.ShouldBe(codigo);
        _modelo.Conversas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Pergunta_com_mais_de_300_caracteres_e_recusada_sem_ir_ao_modelo()
    {
        var resultado = await PerguntarAsync(new string('a', 301));

        resultado.Erro.ShouldBe(ErrosDePerguntas.PerguntaMuitoLonga);
        ErrosDePerguntas.PerguntaMuitoLonga.Mensagem.ShouldBe("Use no máximo 300 caracteres.");
        _modelo.Conversas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Pergunta_com_300_caracteres_vai_ao_modelo()
    {
        var resultado = await PerguntarAsync(new string('a', 300));

        resultado.Sucesso.ShouldBeTrue();
    }

    private Task<Resultado<RespostaDaPergunta>> PerguntarAsync(string? pergunta = Pergunta)
    {
        var handler = new ResponderPerguntaHandler(_sessao, _modelo, new FerramentasDeAnalise(_consulta, _relogio), _relogio);

        return handler.ExecutarAsync(new ResponderPerguntaComando(pergunta), CancellationToken.None);
    }
}
