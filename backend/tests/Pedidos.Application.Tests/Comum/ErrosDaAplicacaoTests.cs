using Pedidos.Application.Comum;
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
}
