using Pedidos.Application.Comum;
using Pedidos.Application.Pedidos;
using Pedidos.Application.Pedidos.CriarPedido;
using Pedidos.Application.Tests.Pedidos.Suporte;
using Pedidos.Application.Tests.Suporte;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;
using Shouldly;

namespace Pedidos.Application.Tests.Pedidos;

public sealed class CriarPedidoHandlerTests
{
    private readonly AmbienteDePedidos _ambiente = new();

    private static CriarPedidoComando EmTexto(string? cliente = "Maria Souza", string? produto = "Curso de Excel", decimal? valor = 249.90m) =>
        new(cliente, null, produto, null, valor);

    private static CriarPedidoComando PorId(Guid? clienteId, Guid? produtoId, decimal? valor = 249.90m) =>
        new(null, clienteId, null, produtoId, valor);

    private Task<Resultado<PedidoRegistrado>> CriarAsync(CriarPedidoComando comando) =>
        _ambiente.Criar.ExecutarAsync(comando, CancellationToken.None);

    [Fact]
    public async Task Pedido_em_texto_usa_o_cliente_e_o_produto_que_ja_existem_com_o_nome()
    {
        var maria = _ambiente.ComCliente("Maria Souza");
        var excel = _ambiente.ComProduto("Curso de Excel", preco: 300m);

        var resultado = await CriarAsync(EmTexto("  maria   SOUZA ", "curso de excel", 249.90m));

        var pedido = _ambiente.Pedidos.Itens.ShouldHaveSingleItem();
        pedido.ContaId.ShouldBe(AmbienteDePedidos.Conta);
        pedido.Cliente.ShouldBe(new ClienteDoPedido(maria.Id, maria.Nome));
        pedido.Produto.ShouldBe(new ProdutoDoPedido(excel.Id, excel.Nome, excel.Preco));
        pedido.Valor.Valor.ShouldBe(249.90m);
        pedido.Status.ShouldBe(StatusDoPedido.Pendente);
        pedido.DataCriacao.ShouldBe(AmbienteDePedidos.Agora);
        pedido.Eventos.ShouldHaveSingleItem().ShouldBeOfType<PedidoCriado>();

        _ambiente.Clientes.Itens.ShouldBe([maria]);
        _ambiente.Produtos.Itens.ShouldBe([excel]);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);

        var registrado = resultado.Valor;
        registrado.Id.ShouldBe(pedido.Id);
        registrado.Cliente.Valor.ShouldBe("Maria Souza");
        registrado.ClienteId.ShouldBe(maria.Id);
        registrado.Produto.Valor.ShouldBe("Curso de Excel");
        registrado.ProdutoId.ShouldBe(excel.Id);
        registrado.Valor.Valor.ShouldBe(249.90m);
        registrado.Status.ShouldBe(StatusDoPedido.Pendente);
        registrado.DataCriacao.ShouldBe(AmbienteDePedidos.Agora);
    }

    [Fact]
    public async Task Pedido_em_texto_com_nome_novo_cadastra_o_cliente_sem_email_e_o_produto_com_o_preco_igual_ao_valor()
    {
        var resultado = await CriarAsync(EmTexto(" Maria Souza ", " Curso de Excel ", 199.90m));

        var cliente = _ambiente.Clientes.Itens.ShouldHaveSingleItem();
        cliente.ContaId.ShouldBe(AmbienteDePedidos.Conta);
        cliente.Nome.Valor.ShouldBe("Maria Souza");
        cliente.Email.ShouldBeNull();
        cliente.CriadoEm.ShouldBe(AmbienteDePedidos.Agora);

        var produto = _ambiente.Produtos.Itens.ShouldHaveSingleItem();
        produto.ContaId.ShouldBe(AmbienteDePedidos.Conta);
        produto.Nome.Valor.ShouldBe("Curso de Excel");
        produto.Preco.Valor.ShouldBe(199.90m);

        resultado.Valor.ClienteId.ShouldBe(cliente.Id);
        resultado.Valor.ProdutoId.ShouldBe(produto.Id);
        _ambiente.Pedidos.Itens.ShouldHaveSingleItem().Produto.PrecoDeCadastro.Valor.ShouldBe(199.90m);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
    }

    [Fact]
    public async Task Cadastro_de_mesmo_nome_em_outra_conta_nao_e_usado_e_o_pedido_cadastra_o_da_propria_conta()
    {
        var deOutraConta = _ambiente.ComCliente("Maria Souza", conta: AmbienteDePedidos.OutraConta);
        _ambiente.ComProduto("Curso de Excel", conta: AmbienteDePedidos.OutraConta);

        var resultado = await CriarAsync(EmTexto());

        resultado.Valor.ClienteId.ShouldNotBe(deOutraConta.Id);
        _ambiente.Clientes.Itens.Count(cliente => cliente.ContaId == AmbienteDePedidos.Conta).ShouldBe(1);
        _ambiente.Produtos.Itens.Count(produto => produto.ContaId == AmbienteDePedidos.Conta).ShouldBe(1);
    }

    [Fact]
    public async Task Nome_de_cliente_com_mais_de_um_cadastro_e_recusado_com_os_candidatos_da_conta_e_nada_e_gravado()
    {
        var primeira = _ambiente.ComCliente("Maria Souza", email: "maria@exemplo.com");
        var segunda = _ambiente.ComCliente("maria souza");
        _ambiente.ComCliente("Maria Souza", conta: AmbienteDePedidos.OutraConta);

        var resultado = await CriarAsync(EmTexto(produto: "Produto novo"));

        var erro = resultado.Erro.ShouldNotBeNull();
        erro.Tipo.ShouldBe(TipoDeErro.RegraDeNegocio);
        erro.Codigo.ShouldBe("pedido.cliente_ambiguo");
        erro.Mensagem.ShouldBe("Mais de um cliente com esse nome.");
        erro.Detalhe.ShouldBe("Informar cliente_id.");
        erro.Dados[ErrosDeCriarPedido.DadoDoCampo].ShouldBe("cliente");
        erro.Dados[ErrosDeCriarPedido.DadoDosCandidatos].ShouldBeAssignableTo<IReadOnlyList<ClienteCandidato>>().ShouldBe(
        [
            new ClienteCandidato(primeira.Id.Valor, "Maria Souza", "maria@exemplo.com", primeira.CriadoEm),
            new ClienteCandidato(segunda.Id.Valor, "maria souza", null, segunda.CriadoEm),
        ]);

        NadaFoiGravado(clientes: 3, produtos: 0);
    }

    [Fact]
    public async Task Nome_de_produto_com_mais_de_um_cadastro_e_recusado_com_os_candidatos_da_conta_e_nada_e_gravado()
    {
        var primeiro = _ambiente.ComProduto("Curso de Excel", preco: 249.90m);
        var segundo = _ambiente.ComProduto("CURSO DE EXCEL", preco: 99m);
        _ambiente.ComProduto("Curso de Excel", conta: AmbienteDePedidos.OutraConta);

        var resultado = await CriarAsync(EmTexto(cliente: "Cliente novo"));

        var erro = resultado.Erro.ShouldNotBeNull();
        erro.Tipo.ShouldBe(TipoDeErro.RegraDeNegocio);
        erro.Codigo.ShouldBe("pedido.produto_ambiguo");
        erro.Mensagem.ShouldBe("Mais de um produto com esse nome.");
        erro.Detalhe.ShouldBe("Informar produto_id.");
        erro.Dados[ErrosDeCriarPedido.DadoDoCampo].ShouldBe("produto");
        erro.Dados[ErrosDeCriarPedido.DadoDosCandidatos].ShouldBeAssignableTo<IReadOnlyList<ProdutoCandidato>>().ShouldBe(
        [
            new ProdutoCandidato(primeiro.Id.Valor, "Curso de Excel", 249.90m, primeiro.CriadoEm),
            new ProdutoCandidato(segundo.Id.Valor, "CURSO DE EXCEL", 99.00m, segundo.CriadoEm),
        ]);

        // O cliente novo não fica cadastrado: o pedido inteiro foi recusado.
        NadaFoiGravado(clientes: 0, produtos: 3);
    }

    [Fact]
    public async Task Pedido_por_id_usa_os_cadastros_da_conta()
    {
        var maria = _ambiente.ComCliente();
        var excel = _ambiente.ComProduto(preco: 300m);

        var resultado = await CriarAsync(PorId(maria.Id.Valor, excel.Id.Valor, 249.90m));

        var pedido = _ambiente.Pedidos.Itens.ShouldHaveSingleItem();
        pedido.Cliente.Id.ShouldBe(maria.Id);
        pedido.Produto.ShouldBe(new ProdutoDoPedido(excel.Id, excel.Nome, excel.Preco));
        pedido.Valor.Valor.ShouldBe(249.90m);
        resultado.Valor.Id.ShouldBe(pedido.Id);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
    }

    [Fact]
    public async Task As_formas_sao_independentes_por_campo()
    {
        var maria = _ambiente.ComCliente();
        var excel = _ambiente.ComProduto();

        var clienteEmTexto = await CriarAsync(new CriarPedidoComando("Maria Souza", null, null, excel.Id.Valor, 10m));
        var produtoEmTexto = await CriarAsync(new CriarPedidoComando(null, maria.Id.Valor, "Curso de Excel", null, 10m));

        clienteEmTexto.Valor.ClienteId.ShouldBe(maria.Id);
        clienteEmTexto.Valor.ProdutoId.ShouldBe(excel.Id);
        produtoEmTexto.Valor.ClienteId.ShouldBe(maria.Id);
        produtoEmTexto.Valor.ProdutoId.ShouldBe(excel.Id);
        _ambiente.Pedidos.Itens.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Cliente_por_id_que_nao_existe_ou_e_de_outra_conta_e_nao_encontrado_e_nada_e_gravado()
    {
        var deOutraConta = _ambiente.ComCliente(conta: AmbienteDePedidos.OutraConta);
        var excel = _ambiente.ComProduto();

        var inexistente = await CriarAsync(PorId(Guid.NewGuid(), excel.Id.Valor));
        var daOutraConta = await CriarAsync(PorId(deOutraConta.Id.Valor, excel.Id.Valor));

        inexistente.Erro.ShouldBe(ErrosDeCliente.NaoEncontrado);
        daOutraConta.Erro.ShouldBe(ErrosDeCliente.NaoEncontrado);
        NadaFoiGravado(clientes: 1, produtos: 1);
    }

    [Fact]
    public async Task Produto_por_id_que_nao_existe_ou_e_de_outra_conta_e_nao_encontrado_e_nada_e_gravado()
    {
        var deOutraConta = _ambiente.ComProduto(conta: AmbienteDePedidos.OutraConta);

        var inexistente = await CriarAsync(new CriarPedidoComando("Cliente novo", null, null, Guid.NewGuid(), 10m));
        var daOutraConta = await CriarAsync(new CriarPedidoComando("Cliente novo", null, null, deOutraConta.Id.Valor, 10m));

        inexistente.Erro.ShouldBe(ErrosDeProduto.NaoEncontrado);
        daOutraConta.Erro.ShouldBe(ErrosDeProduto.NaoEncontrado);

        // O cliente que o pedido cadastraria pelo nome não fica: o pedido inteiro foi recusado.
        NadaFoiGravado(clientes: 0, produtos: 1);
    }

    public static TheoryData<CriarPedidoComando, ErroDeDominio> FormasInvalidas => new()
    {
        { new CriarPedidoComando("Maria Souza", Guid.NewGuid(), "Curso de Excel", null, 10m), ErrosDeCriarPedido.ClienteEmDuasFormas },
        { new CriarPedidoComando("Maria Souza", null, "Curso de Excel", Guid.NewGuid(), 10m), ErrosDeCriarPedido.ProdutoEmDuasFormas },
        { new CriarPedidoComando(null, null, "Curso de Excel", null, 10m), ErrosDeCriarPedido.ClienteNaoInformado },
        { new CriarPedidoComando("Maria Souza", null, null, null, 10m), ErrosDeCriarPedido.ProdutoNaoInformado },
        { new CriarPedidoComando(null, null, null, null, 10m), ErrosDeCriarPedido.ClienteNaoInformado },
    };

    [Theory]
    [MemberData(nameof(FormasInvalidas))]
    public async Task Cliente_ou_produto_sem_exatamente_uma_forma_e_recusado_e_nada_e_travado_nem_gravado(
        CriarPedidoComando comando,
        ErroDeDominio erroEsperado)
    {
        var resultado = await CriarAsync(comando);

        resultado.Erro.ShouldBe(erroEsperado);
        erroEsperado.Tipo.ShouldBe(TipoDeErro.Validacao);
        _ambiente.Travas.ShouldBeEmpty();
        NadaFoiGravado(clientes: 0, produtos: 0);
    }

    public static TheoryData<string?, string?, decimal?, ErroDeDominio> DadosInvalidos => new()
    {
        { "Maria Souza", "Curso de Excel", null, ErrosDeNome.Obrigatorio },
        { "Maria Souza", "Curso de Excel", 0m, ErrosDeDinheiro.DeveSerPositivo },
        { "Maria Souza", "Curso de Excel", -10m, ErrosDeDinheiro.DeveSerPositivo },
        { "Maria Souza", "Curso de Excel", 10.555m, ErrosDeDinheiro.CasasDecimais },
        { "Maria Souza", "Curso de Excel", 10_000_000_000m, ErrosDeDinheiro.AcimaDoLimite },
        { "   ", "Curso de Excel", 10m, ErrosDeNome.Obrigatorio },
        { "Maria Souza", new string('a', 121), 10m, ErrosDeNome.MuitoLongo },
    };

    [Theory]
    [MemberData(nameof(DadosInvalidos))]
    public async Task Nome_ou_valor_invalido_e_recusado_e_nada_e_gravado(
        string? cliente,
        string? produto,
        decimal? valor,
        ErroDeDominio erroEsperado)
    {
        var resultado = await CriarAsync(EmTexto(cliente, produto, valor));

        resultado.Erro.ShouldBe(erroEsperado);
        NadaFoiGravado(clientes: 0, produtos: 0);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida_e_nada_e_travado_nem_gravado()
    {
        _ambiente.Sessao.ContaId = null;

        var resultado = await CriarAsync(EmTexto());

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
        _ambiente.Travas.ShouldBeEmpty();
        NadaFoiGravado(clientes: 0, produtos: 0);
    }

    // Busca e cadastro por nome rodam sob a trava do nome. Usar um cadastro existente pede a trava dele,
    // a mesma da exclusão. Cliente sempre antes de produto, para dois pedidos não se travarem.
    [Fact]
    public async Task Pedido_em_texto_trava_o_nome_e_depois_o_cadastro_encontrado_com_o_cliente_antes_do_produto()
    {
        var maria = _ambiente.ComCliente();
        var excel = _ambiente.ComProduto();

        await CriarAsync(EmTexto(" MARIA souza", "Curso de Excel"));

        _ambiente.Travas.ShouldBe(
        [
            "nome de cliente:maria souza",
            $"cliente:{maria.Id}",
            "nome de produto:curso de excel",
            $"produto:{excel.Id}",
        ]);
    }

    [Fact]
    public async Task Pedido_em_texto_com_nomes_novos_so_trava_os_nomes()
    {
        await CriarAsync(EmTexto());

        _ambiente.Travas.ShouldBe(["nome de cliente:maria souza", "nome de produto:curso de excel"]);
    }

    [Fact]
    public async Task Pedido_por_id_trava_o_cliente_antes_do_produto()
    {
        var maria = _ambiente.ComCliente();
        var excel = _ambiente.ComProduto();

        await CriarAsync(PorId(maria.Id.Valor, excel.Id.Valor));
        await CriarAsync(new CriarPedidoComando(null, maria.Id.Valor, "Curso de Excel", null, 10m));
        await CriarAsync(new CriarPedidoComando("Maria Souza", null, null, excel.Id.Valor, 10m));

        _ambiente.Travas.ShouldBe(
        [
            $"cliente:{maria.Id}",
            $"produto:{excel.Id}",
            $"cliente:{maria.Id}",
            "nome de produto:curso de excel",
            $"produto:{excel.Id}",
            "nome de cliente:maria souza",
            $"cliente:{maria.Id}",
            $"produto:{excel.Id}",
        ]);
    }

    // A trava vem antes da leitura: o cadastro excluído enquanto o pedido esperava já não é usado.
    [Fact]
    public async Task Cliente_excluido_enquanto_o_pedido_por_id_esperava_a_trava_e_nao_encontrado()
    {
        var maria = _ambiente.ComCliente();
        var excel = _ambiente.ComProduto();
        _ambiente.Clientes.EnquantoEsperaATrava = id => _ambiente.Clientes.Itens.RemoveAll(cliente => cliente.Id == id);

        var resultado = await CriarAsync(PorId(maria.Id.Valor, excel.Id.Valor));

        resultado.Erro.ShouldBe(ErrosDeCliente.NaoEncontrado);
        _ambiente.Pedidos.Itens.ShouldBeEmpty();
    }

    [Fact]
    public async Task Produto_excluido_enquanto_o_pedido_por_id_esperava_a_trava_e_nao_encontrado()
    {
        var maria = _ambiente.ComCliente();
        var excel = _ambiente.ComProduto();
        _ambiente.Produtos.EnquantoEsperaATrava = id => _ambiente.Produtos.Itens.RemoveAll(produto => produto.Id == id);

        var resultado = await CriarAsync(PorId(maria.Id.Valor, excel.Id.Valor));

        resultado.Erro.ShouldBe(ErrosDeProduto.NaoEncontrado);
        _ambiente.Pedidos.Itens.ShouldBeEmpty();
    }

    // Em texto, o nome que ficou livre pela exclusão é cadastrado de novo, como se não houvesse nenhum.
    [Fact]
    public async Task Cadastro_excluido_enquanto_o_pedido_em_texto_esperava_a_trava_e_cadastrado_de_novo()
    {
        var maria = _ambiente.ComCliente();
        var excel = _ambiente.ComProduto();
        _ambiente.Clientes.EnquantoEsperaATrava = id => _ambiente.Clientes.Itens.RemoveAll(cliente => cliente.Id == id);
        _ambiente.Produtos.EnquantoEsperaATrava = id => _ambiente.Produtos.Itens.RemoveAll(produto => produto.Id == id);

        var resultado = await CriarAsync(EmTexto(valor: 99m));

        resultado.Valor.ClienteId.ShouldNotBe(maria.Id);
        resultado.Valor.ProdutoId.ShouldNotBe(excel.Id);
        _ambiente.Clientes.Itens.ShouldHaveSingleItem().Id.ShouldBe(resultado.Valor.ClienteId);
        _ambiente.Produtos.Itens.ShouldHaveSingleItem().Preco.Valor.ShouldBe(99m);
    }

    private void NadaFoiGravado(int clientes, int produtos)
    {
        _ambiente.Pedidos.Itens.ShouldBeEmpty();
        _ambiente.Clientes.Itens.Count.ShouldBe(clientes);
        _ambiente.Produtos.Itens.Count.ShouldBe(produtos);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Pedido_criado_soma_um_em_pedidos_criados()
    {
        using var medicoes = new MedicoesCapturadas(_ambiente.Medidores);

        (await CriarAsync(EmTexto())).Sucesso.ShouldBeTrue();

        medicoes.De(MetricasDePedidos.Criados).ShouldHaveSingleItem().Valor.ShouldBe(1);
    }

    [Fact]
    public async Task Pedido_recusado_nao_soma_em_pedidos_criados()
    {
        using var medicoes = new MedicoesCapturadas(_ambiente.Medidores);

        (await CriarAsync(EmTexto(valor: 0m))).Falhou.ShouldBeTrue();

        medicoes.De(MetricasDePedidos.Criados).ShouldBeEmpty();
    }
}
