using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Tests.Suporte;
using Shouldly;

namespace Pedidos.Domain.Tests.Catalogo;

public sealed class ProdutoTests
{
    private static readonly ProdutoId Id = new(Guid.Parse("0193f6a4-0000-7000-8000-000000000001"));

    private static Produto ProdutoCadastrado() =>
        Produto.Cadastrar(Id, Dados.Conta, Dados.Produto(), Dados.Reais(249.90m), Dados.Agora);

    [Fact]
    public void Produto_cadastrado_pertence_a_conta_e_guarda_nome_preco_e_data()
    {
        var produto = ProdutoCadastrado();

        produto.Id.ShouldBe(Id);
        produto.ContaId.ShouldBe(Dados.Conta);
        produto.Nome.Valor.ShouldBe("Curso de Excel");
        produto.Preco.Valor.ShouldBe(249.90m);
        produto.CriadoEm.ShouldBe(Dados.Agora);
    }

    [Fact]
    public void Alterar_troca_nome_e_preco_e_mantem_conta_e_data_de_cadastro()
    {
        var produto = ProdutoCadastrado();

        produto.Alterar(Dados.Produto("Curso de Excel Avançado"), Dados.Reais(349m));

        produto.Nome.Valor.ShouldBe("Curso de Excel Avançado");
        produto.Preco.Valor.ShouldBe(349m);
        produto.ContaId.ShouldBe(Dados.Conta);
        produto.CriadoEm.ShouldBe(Dados.Agora);
    }
}
