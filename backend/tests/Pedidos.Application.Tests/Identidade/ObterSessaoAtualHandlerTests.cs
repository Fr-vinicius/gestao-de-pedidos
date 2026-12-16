using Pedidos.Application.Identidade;
using Pedidos.Application.Tests.Identidade.Suporte;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Identidade;

public sealed class ObterSessaoAtualHandlerTests
{
    private readonly AmbienteDeIdentidade _ambiente = new();

    [Fact]
    public async Task Devolve_o_usuario_e_a_conta_da_requisicao()
    {
        var (usuario, _) = await _ambiente.ComMariaCadastradaAsync();
        _ambiente.Autenticar(usuario);

        var resultado = await _ambiente.ObterSessaoAtual.ExecutarAsync(CancellationToken.None);

        var sessao = resultado.Valor;
        sessao.UsuarioId.ShouldBe(usuario.Id);
        sessao.UsuarioNome.ShouldBe("Maria Souza");
        sessao.UsuarioEmail.Endereco.ShouldBe(AmbienteDeIdentidade.Email);
        sessao.ContaId.ShouldBe(usuario.ContaId);
        sessao.ContaNome.ShouldBe("Loja da Maria");
    }

    [Fact]
    public async Task Requisicao_sem_usuario_e_sessao_invalida()
    {
        await _ambiente.ComMariaCadastradaAsync();

        var resultado = await _ambiente.ObterSessaoAtual.ExecutarAsync(CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
    }

    [Fact]
    public async Task Usuario_que_nao_existe_mais_e_sessao_invalida()
    {
        var (usuario, _) = await _ambiente.ComMariaCadastradaAsync();
        _ambiente.Autenticar(usuario);
        _ambiente.Usuarios.Itens.Clear();

        var resultado = await _ambiente.ObterSessaoAtual.ExecutarAsync(CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
    }

    [Fact]
    public async Task Token_com_a_conta_de_outro_e_sessao_invalida()
    {
        var (usuario, _) = await _ambiente.ComMariaCadastradaAsync();
        var (joao, _) = await _ambiente.ComMariaCadastradaAsync(email: "joao@exemplo.com");
        _ambiente.Requisicao.UsuarioId = usuario.Id;
        _ambiente.Requisicao.ContaId = joao.ContaId;

        var resultado = await _ambiente.ObterSessaoAtual.ExecutarAsync(CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
    }

    [Fact]
    public void Sessao_invalida_e_erro_de_nao_autorizado_com_codigo_estavel()
    {
        ErrosDeSessao.Invalida.Tipo.ShouldBe(TipoDeErro.NaoAutorizado);
        ErrosDeSessao.Invalida.Codigo.ShouldBe("sessao.invalida");
        ErrosDeSessao.Invalida.Mensagem.ShouldEndWith(".");
    }
}
