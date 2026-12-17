using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;
using Pedidos.Domain.Pedidos;
using Shouldly;

namespace Pedidos.Domain.Tests.Comum;

/// <summary>
/// O tipo do erro decide o tratamento em todo o sistema. Trocar o tipo de um erro muda a resposta
/// da API, então cada um fica travado aqui.
/// </summary>
public sealed class TiposDeErroTests
{
    public static TheoryData<ErroDeDominio, TipoDeErro> ErrosDoDominio => new()
    {
        { ErrosDeDinheiro.DeveSerPositivo, TipoDeErro.Validacao },
        { ErrosDeDinheiro.CasasDecimais, TipoDeErro.Validacao },
        { ErrosDeDinheiro.AcimaDoLimite, TipoDeErro.Validacao },
        { ErrosDeEmail.Invalido, TipoDeErro.Validacao },
        { ErrosDeNome.Obrigatorio, TipoDeErro.Validacao },
        { ErrosDeNome.MuitoLongo, TipoDeErro.Validacao },
        { ErrosDeUsuario.SenhaSemHash, TipoDeErro.Validacao },
        { ErrosDeUsuario.EmailJaCadastrado, TipoDeErro.Conflito },
        { ErrosDeUsuario.CredenciaisInvalidas, TipoDeErro.NaoAutorizado },
        { ErrosDeSenha.TamanhoInvalido, TipoDeErro.Validacao },
        { ErrosDeRefreshToken.Inativo, TipoDeErro.NaoAutorizado },
        { ErrosDeCliente.NaoEncontrado, TipoDeErro.NaoEncontrado },
        { ErrosDeCliente.ComPedidos, TipoDeErro.Conflito },
        { ErrosDeProduto.NaoEncontrado, TipoDeErro.NaoEncontrado },
        { ErrosDeProduto.ComPedidos, TipoDeErro.Conflito },
        { ErrosDePedido.NaoEncontrado, TipoDeErro.NaoEncontrado },
        {
            ErrosDePedido.TransicaoInvalida(StatusDoPedido.Pendente, StatusDoPedido.Finalizado),
            TipoDeErro.RegraDeNegocio
        },
    };

    [Theory]
    [MemberData(nameof(ErrosDoDominio))]
    public void Cada_erro_tem_o_tipo_que_decide_o_tratamento(ErroDeDominio erro, TipoDeErro tipoEsperado)
    {
        erro.Tipo.ShouldBe(tipoEsperado);
    }

    [Fact]
    public void Todo_erro_tem_codigo_estavel_e_mensagem_em_frase()
    {
        var erros = ErrosDoDominio.Select(linha => linha[0]).OfType<ErroDeDominio>().ToList();

        erros.ShouldNotBeEmpty();
        foreach (var erro in erros)
        {
            erro.Codigo.ShouldMatch("^[a-z_]+\\.[a-z_]+$");
            erro.Mensagem.ShouldEndWith(".");
        }
    }

    [Fact]
    public void Cadastro_com_pedido_e_recusado_com_o_texto_combinado()
    {
        ErrosDeCliente.ComPedidos.Mensagem.ShouldBe("Cliente com pedidos não pode ser excluído.");
        ErrosDeProduto.ComPedidos.Mensagem.ShouldBe("Produto com pedidos não pode ser excluído.");
    }

    [Fact]
    public void As_fabricas_de_erro_marcam_o_tipo_certo()
    {
        ErroDeDominio.Validacao("a.b", "Mensagem.").Tipo.ShouldBe(TipoDeErro.Validacao);
        ErroDeDominio.RegraDeNegocio("a.b", "Mensagem.").Tipo.ShouldBe(TipoDeErro.RegraDeNegocio);
        ErroDeDominio.NaoEncontrado("a.b", "Mensagem.").Tipo.ShouldBe(TipoDeErro.NaoEncontrado);
        ErroDeDominio.Conflito("a.b", "Mensagem.").Tipo.ShouldBe(TipoDeErro.Conflito);
        ErroDeDominio.NaoAutorizado("a.b", "Mensagem.").Tipo.ShouldBe(TipoDeErro.NaoAutorizado);
        ErroDeDominio.Indisponivel("a.b", "Mensagem.").Tipo.ShouldBe(TipoDeErro.Indisponivel);
    }

    [Fact]
    public void Erro_sem_detalhe_nem_dados_sai_so_com_tipo_codigo_e_mensagem()
    {
        ErrosDePedido.NaoEncontrado.Mensagem.ShouldBe("Pedido não encontrado.");
        ErrosDePedido.NaoEncontrado.Detalhe.ShouldBeNull();
        ErrosDePedido.NaoEncontrado.Dados.ShouldBeEmpty();
    }
}
