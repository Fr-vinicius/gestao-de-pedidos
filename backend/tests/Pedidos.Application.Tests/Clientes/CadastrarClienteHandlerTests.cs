using Pedidos.Application.Clientes.CadastrarCliente;
using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Clientes.Suporte;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Clientes;

public sealed class CadastrarClienteHandlerTests
{
    private readonly AmbienteDeClientes _ambiente = new();

    [Fact]
    public async Task Cadastro_grava_o_cliente_na_conta_da_sessao_e_devolve_o_cadastro()
    {
        var resultado = await _ambiente.Cadastrar.ExecutarAsync(
            new CadastrarClienteComando("  Maria Souza ", " Maria@Exemplo.com "),
            CancellationToken.None);

        var cliente = _ambiente.Clientes.Itens.ShouldHaveSingleItem();
        cliente.ContaId.ShouldBe(AmbienteDeClientes.Conta);
        cliente.Nome.Valor.ShouldBe("Maria Souza");
        cliente.Email.ShouldNotBeNull().Endereco.ShouldBe("maria@exemplo.com");
        cliente.CriadoEm.ShouldBe(AmbienteDeClientes.Agora);

        var cadastrado = resultado.Valor;
        cadastrado.Id.ShouldBe(cliente.Id);
        cadastrado.Nome.ShouldBe(cliente.Nome);
        cadastrado.Email.ShouldBe(cliente.Email);
        cadastrado.CriadoEm.ShouldBe(AmbienteDeClientes.Agora);

        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
    }

    [Fact]
    public async Task Cadastro_sem_email_grava_o_cliente_sem_email()
    {
        var resultado = await _ambiente.Cadastrar.ExecutarAsync(
            new CadastrarClienteComando("Maria Souza", Email: null),
            CancellationToken.None);

        resultado.Valor.Email.ShouldBeNull();
        _ambiente.Clientes.Itens.ShouldHaveSingleItem().Email.ShouldBeNull();
    }

    [Fact]
    public async Task Nome_repetido_e_aceito_e_cada_cadastro_tem_o_proprio_id()
    {
        var primeiro = await _ambiente.Cadastrar.ExecutarAsync(new CadastrarClienteComando("Maria Souza", null), CancellationToken.None);
        var segundo = await _ambiente.Cadastrar.ExecutarAsync(new CadastrarClienteComando("Maria Souza", null), CancellationToken.None);

        segundo.Valor.Id.ShouldNotBe(primeiro.Valor.Id);
        _ambiente.Clientes.Itens.Count.ShouldBe(2);
    }

    public static TheoryData<string?, string?, ErroDeDominio> CadastrosInvalidos => new()
    {
        { null, null, ErrosDeNome.Obrigatorio },
        { "   ", null, ErrosDeNome.Obrigatorio },
        { new string('a', 121), null, ErrosDeNome.MuitoLongo },
        { "Maria Souza", "sem-arroba", ErrosDeEmail.Invalido },
        { "Maria Souza", "", ErrosDeEmail.Invalido },
    };

    [Theory]
    [MemberData(nameof(CadastrosInvalidos))]
    public async Task Dado_invalido_e_recusado_e_nada_e_gravado(string? nome, string? email, ErroDeDominio erroEsperado)
    {
        var resultado = await _ambiente.Cadastrar.ExecutarAsync(new CadastrarClienteComando(nome, email), CancellationToken.None);

        resultado.Erro.ShouldBe(erroEsperado);
        _ambiente.Clientes.Itens.ShouldBeEmpty();
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida_e_nada_e_gravado()
    {
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Cadastrar.ExecutarAsync(new CadastrarClienteComando("Maria Souza", null), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
        _ambiente.Clientes.Itens.ShouldBeEmpty();
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }
}
