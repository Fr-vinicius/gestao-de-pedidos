using Pedidos.Application.Analises;
using Pedidos.Application.Analises.Ferramentas;
using Pedidos.Application.Catalogo.ListarProdutos;
using Pedidos.Application.Clientes.ListarClientes;
using Pedidos.Application.Comum;
using Pedidos.Application.Pedidos.CriarPedido;
using Pedidos.Application.Pedidos.ListarPedidos;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Comum;

/// <summary>
/// O tipo do erro decide a resposta da API. Os erros que nascem na aplicação ficam travados aqui, como
/// os do domínio ficam em TiposDeErroTests.
/// </summary>
public sealed class ErrosDaAplicacaoTests
{
    public static TheoryData<ErroDeDominio, TipoDeErro, string> Erros => new()
    {
        { ErrosDeSessao.Invalida, TipoDeErro.NaoAutorizado, "sessao.invalida" },
        { ErrosDePaginacao.PaginaInvalida, TipoDeErro.Validacao, "paginacao.pagina_invalida" },
        { ErrosDePaginacao.TamanhoInvalido, TipoDeErro.Validacao, "paginacao.tamanho_invalido" },
        { ErrosDeIdempotencia.ChaveObrigatoria, TipoDeErro.Validacao, "idempotencia.chave_obrigatoria" },
        { ErrosDeIdempotencia.ChaveInvalida, TipoDeErro.Validacao, "idempotencia.chave_invalida" },
        { ErrosDeIdempotencia.EmAndamento, TipoDeErro.Conflito, "idempotencia.em_andamento" },
        { ErrosDeIdempotencia.ChaveReutilizada, TipoDeErro.RegraDeNegocio, "idempotencia.chave_reutilizada" },
        { ErrosDeCriarPedido.ClienteNaoInformado, TipoDeErro.Validacao, "pedido.cliente_nao_informado" },
        { ErrosDeCriarPedido.ClienteEmDuasFormas, TipoDeErro.Validacao, "pedido.cliente_em_duas_formas" },
        { ErrosDeCriarPedido.ProdutoNaoInformado, TipoDeErro.Validacao, "pedido.produto_nao_informado" },
        { ErrosDeCriarPedido.ProdutoEmDuasFormas, TipoDeErro.Validacao, "pedido.produto_em_duas_formas" },
        { ErrosDeFiltroDePedidos.StatusInvalido, TipoDeErro.Validacao, "pedido.status_invalido" },
        { ErrosDeFiltroDePedidos.OrdemInvalida, TipoDeErro.Validacao, "pedido.ordem_invalida" },
        { ErrosDeFiltroDeClientes.OrdemInvalida, TipoDeErro.Validacao, "cliente.ordem_invalida" },
        { ErrosDeFiltroDeProdutos.OrdemInvalida, TipoDeErro.Validacao, "produto.ordem_invalida" },
        { ErrosDePerguntas.PerguntaObrigatoria, TipoDeErro.Validacao, "pergunta.obrigatoria" },
        { ErrosDePerguntas.PerguntaMuitoLonga, TipoDeErro.Validacao, "pergunta.muito_longa" },
        { ErrosDePerguntas.Desativado, TipoDeErro.Indisponivel, "perguntas.desativado" },
        { ErrosDePerguntas.ProvedorIndisponivel, TipoDeErro.Indisponivel, "perguntas.provedor_indisponivel" },
        { ErrosDePerguntas.TempoEsgotado, TipoDeErro.Indisponivel, "perguntas.tempo_esgotado" },
        { ErrosDePerguntas.LimiteDeConsultas, TipoDeErro.Indisponivel, "perguntas.limite_de_consultas" },
        { ErrosDePerguntas.RespostaIncompleta, TipoDeErro.Indisponivel, "perguntas.resposta_incompleta" },
        { ErrosDeArgumento.NaoEObjeto, TipoDeErro.Validacao, "analises.argumento_invalido" },
        { ErrosDeArgumento.DatasDoPersonalizado, TipoDeErro.Validacao, "analises.argumento_invalido" },
        { ErrosDeArgumento.IntervaloInvertido, TipoDeErro.Validacao, "analises.argumento_invalido" },
        { ErrosDeArgumento.CampoDesconhecido("conta_id", ["periodo"]), TipoDeErro.Validacao, "analises.argumento_invalido" },
        { ErrosDeArgumento.CampoObrigatorio("periodo", ["hoje"]), TipoDeErro.Validacao, "analises.argumento_invalido" },
        { ErrosDeArgumento.OpcaoInvalida("periodo", ["hoje"]), TipoDeErro.Validacao, "analises.argumento_invalido" },
        { ErrosDeArgumento.InteiroInvalido("limite", 10), TipoDeErro.Validacao, "analises.argumento_invalido" },
        { ErrosDeArgumento.DataInvalida("de"), TipoDeErro.Validacao, "analises.argumento_invalido" },
        { ErrosDeArgumento.FerramentaDesconhecida("apagar_pedidos", ["contar_pedidos"]), TipoDeErro.Validacao, "analises.ferramenta_desconhecida" },
        { ErrosDeArgumento.ChamadaRepetida(ErrosDeArgumento.NaoEObjeto), TipoDeErro.Validacao, "analises.chamada_repetida" },
    };

    [Theory]
    [MemberData(nameof(Erros))]
    public void Cada_erro_tem_o_tipo_que_decide_a_resposta_e_o_codigo_estavel(ErroDeDominio erro, TipoDeErro tipo, string codigo)
    {
        erro.Tipo.ShouldBe(tipo);
        erro.Codigo.ShouldBe(codigo);
        erro.Mensagem.ShouldEndWith(".");
    }

    [Fact]
    public void Mensagens_de_paginacao_dizem_a_faixa_aceita()
    {
        ErrosDePaginacao.PaginaInvalida.Mensagem.ShouldBe("Página inválida. Use um número de 1 a 100000.");
        ErrosDePaginacao.TamanhoInvalido.Mensagem.ShouldBe("Tamanho inválido. Use um número de 1 a 100.");
    }

    // O texto é o que a pessoa lê no formulário: diz o que houve e qual campo enviar.
    [Fact]
    public void Mensagens_do_pedido_dizem_qual_campo_enviar()
    {
        ErrosDeCriarPedido.ClienteNaoInformado.Mensagem.ShouldBe("Cliente não informado. Enviar cliente ou cliente_id.");
        ErrosDeCriarPedido.ClienteEmDuasFormas.Mensagem.ShouldBe("Cliente informado de duas formas. Enviar só cliente ou só cliente_id.");
        ErrosDeCriarPedido.ProdutoNaoInformado.Mensagem.ShouldBe("Produto não informado. Enviar produto ou produto_id.");
        ErrosDeCriarPedido.ProdutoEmDuasFormas.Mensagem.ShouldBe("Produto informado de duas formas. Enviar só produto ou só produto_id.");
        ErrosDeFiltroDePedidos.StatusInvalido.Mensagem.ShouldBe("Status inválido. Use Pendente, Processando ou Finalizado.");
    }

    // A mensagem diz o formato e a lista fechada de campos, com os nomes do JSON de cada lista.
    [Fact]
    public void Mensagens_de_ordem_dizem_os_campos_aceitos()
    {
        ErrosDeFiltroDePedidos.OrdemInvalida.Mensagem.ShouldBe("Ordem inválida. Use campo:direcao, com data_criacao, valor, cliente ou produto e asc ou desc.");
        ErrosDeFiltroDeClientes.OrdemInvalida.Mensagem.ShouldBe("Ordem inválida. Use campo:direcao, com nome, email ou criado_em e asc ou desc.");
        ErrosDeFiltroDeProdutos.OrdemInvalida.Mensagem.ShouldBe("Ordem inválida. Use campo:direcao, com nome, preco ou criado_em e asc ou desc.");
    }

    // O texto do módulo desligado é o que a tela mostra no painel desativado: diz onde configurar.
    [Fact]
    public void Mensagens_das_perguntas_dizem_o_que_fazer()
    {
        ErrosDePerguntas.Desativado.Mensagem.ShouldBe("Módulo de perguntas desativado. Configurar a chave do provedor no .env.");
        ErrosDePerguntas.ProvedorIndisponivel.Mensagem.ShouldBe("Provedor de IA indisponível. Tentar novamente em instantes.");
        ErrosDePerguntas.TempoEsgotado.Mensagem.ShouldBe("Pergunta sem resposta em 20 segundos. Tentar novamente em instantes.");
    }
}
