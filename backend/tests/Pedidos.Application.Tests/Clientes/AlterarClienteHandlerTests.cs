using Pedidos.Application.Clientes.AlterarCliente;
using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Clientes.Suporte;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Clientes;

public sealed class AlterarClienteHandlerTests
{
    private readonly AmbienteDeClientes _ambiente = new();

    [Fact]
    public async Task Alteracao_troca_o_nome_e_o_email_e_devolve_o_cadastro()
    {
        var cadastrado = await _ambiente.ComClienteAsync(email: "maria@exemplo.com");

        var resultado = await _ambiente.Alterar.ExecutarAsync(
            new AlterarClienteComando(cadastrado.Id, " Maria S. Lima ", "LIMA@exemplo.com"),
            CancellationToken.None);

        var cliente = _ambiente.Clientes.Itens.ShouldHaveSingleItem();
        cliente.Nome.Valor.ShouldBe("Maria S. Lima");
        cliente.Email.ShouldNotBeNull().Endereco.ShouldBe("lima@exemplo.com");
        cliente.CriadoEm.ShouldBe(cadastrado.CriadoEm);

        resultado.Valor.Id.ShouldBe(cadastrado.Id);
        resultado.Valor.Nome.Valor.ShouldBe("Maria S. Lima");
        resultado.Valor.Email.ShouldBe(cliente.Email);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
    }

    [Fact]
    public async Task Alteracao_sem_email_deixa_o_cliente_sem_email()
    {
        var cadastrado = await _ambiente.ComClienteAsync(email: "maria@exemplo.com");

        var resultado = await _ambiente.Alterar.ExecutarAsync(
            new AlterarClienteComando(cadastrado.Id, "Maria Souza", Email: null),
            CancellationToken.None);

        resultado.Valor.Email.ShouldBeNull();
        _ambiente.Clientes.Itens.ShouldHaveSingleItem().Email.ShouldBeNull();
    }

    [Fact]
    public async Task Alteracao_trava_o_cliente_antes_de_ler()
    {
        var cadastrado = await _ambiente.ComClienteAsync();

        await _ambiente.Alterar.ExecutarAsync(new AlterarClienteComando(cadastrado.Id, "Maria S. Lima", null), CancellationToken.None);

        _ambiente.Clientes.Travados.ShouldBe([cadastrado.Id]);
    }

    [Fact]
    public async Task Cliente_que_nao_existe_e_nao_encontrado()
    {
        var resultado = await _ambiente.Alterar.ExecutarAsync(
            new AlterarClienteComando(new ClienteId(Guid.NewGuid()), "Maria Souza", null),
            CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeCliente.NaoEncontrado);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Cliente_de_outra_conta_e_nao_encontrado_e_continua_como_estava()
    {
        var deOutraConta = await _ambiente.ComClienteAsync("Cliente da outra conta", conta: AmbienteDeClientes.OutraConta);

        var resultado = await _ambiente.Alterar.ExecutarAsync(
            new AlterarClienteComando(deOutraConta.Id, "Tomado", null),
            CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeCliente.NaoEncontrado);
        _ambiente.Clientes.Itens.ShouldHaveSingleItem().Nome.Valor.ShouldBe("Cliente da outra conta");
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    public static TheoryData<string?, string?, ErroDeDominio> AlteracoesInvalidas => new()
    {
        { " ", null, ErrosDeNome.Obrigatorio },
        { new string('a', 121), null, ErrosDeNome.MuitoLongo },
        { "Maria Souza", "a@b", ErrosDeEmail.Invalido },
    };

    [Theory]
    [MemberData(nameof(AlteracoesInvalidas))]
    public async Task Dado_invalido_e_recusado_antes_de_travar_e_o_cliente_continua_como_estava(
        string? nome,
        string? email,
        ErroDeDominio erroEsperado)
    {
        var cadastrado = await _ambiente.ComClienteAsync(email: "maria@exemplo.com");

        var resultado = await _ambiente.Alterar.ExecutarAsync(new AlterarClienteComando(cadastrado.Id, nome, email), CancellationToken.None);

        resultado.Erro.ShouldBe(erroEsperado);
        var cliente = _ambiente.Clientes.Itens.ShouldHaveSingleItem();
        cliente.Nome.Valor.ShouldBe("Maria Souza");
        cliente.Email.ShouldNotBeNull().Endereco.ShouldBe("maria@exemplo.com");
        _ambiente.Clientes.Travados.ShouldBeEmpty();
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida()
    {
        var cadastrado = await _ambiente.ComClienteAsync();
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Alterar.ExecutarAsync(new AlterarClienteComando(cadastrado.Id, "Outro nome", null), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
        _ambiente.Clientes.Itens.ShouldHaveSingleItem().Nome.Valor.ShouldBe("Maria Souza");
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }
}
