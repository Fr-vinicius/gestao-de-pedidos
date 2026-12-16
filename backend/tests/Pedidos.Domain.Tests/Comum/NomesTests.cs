using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Domain.Tests.Comum;

public sealed class NomesTests
{
    [Fact]
    public void Nome_e_guardado_sem_espacos_nas_pontas()
    {
        NomeDoCliente.Criar("  Maria Souza ").Valor.Valor.ShouldBe("Maria Souza");
        NomeDoProduto.Criar("  Curso de Excel ").Valor.Valor.ShouldBe("Curso de Excel");
    }

    // O que se guarda segue a regra do que se compara: dois cadastros não diferem só por espaços.
    [Fact]
    public void Nome_e_guardado_com_um_espaco_so_entre_as_palavras()
    {
        NomeDoCliente.Criar("Maria   Souza").Valor.Valor.ShouldBe("Maria Souza");
        NomeDoProduto.Criar(" Curso\tde \n Excel ").Valor.Valor.ShouldBe("Curso de Excel");
        TextoDeNome.Validar("Ana  Paula").Valor.ShouldBe("Ana Paula");
    }

    [Fact]
    public void Tamanho_maximo_vale_para_o_nome_ja_sem_os_espacos_repetidos()
    {
        var comEspacos = new string('a', 60) + "      " + new string('b', 59);

        TextoDeNome.Validar(comEspacos).Valor.Length.ShouldBe(TextoDeNome.TamanhoMaximo);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    public void Nome_vazio_e_recusado(string? nome)
    {
        NomeDoCliente.Criar(nome).Erro.ShouldBe(ErrosDeNome.Obrigatorio);
        NomeDoProduto.Criar(nome).Erro.ShouldBe(ErrosDeNome.Obrigatorio);
    }

    [Fact]
    public void Nome_com_o_tamanho_maximo_e_aceito()
    {
        var noLimite = new string('a', TextoDeNome.TamanhoMaximo);

        NomeDoCliente.Criar(noLimite).Sucesso.ShouldBeTrue();
        NomeDoProduto.Criar(noLimite).Sucesso.ShouldBeTrue();
    }

    [Fact]
    public void Nome_acima_do_tamanho_maximo_e_recusado()
    {
        var acimaDoLimite = new string('a', TextoDeNome.TamanhoMaximo + 1);

        NomeDoCliente.Criar(acimaDoLimite).Erro.ShouldBe(ErrosDeNome.MuitoLongo);
        NomeDoProduto.Criar(acimaDoLimite).Erro.ShouldBe(ErrosDeNome.MuitoLongo);
    }

    [Fact]
    public void O_tamanho_e_medido_depois_de_tirar_os_espacos_das_pontas()
    {
        var noLimiteComEspacos = "  " + new string('a', TextoDeNome.TamanhoMaximo) + "  ";

        NomeDoCliente.Criar(noLimiteComEspacos).Sucesso.ShouldBeTrue();
    }

    [Fact]
    public void Nomes_com_o_mesmo_texto_sao_iguais()
    {
        NomeDoCliente.Criar("Maria Souza").Valor.ShouldBe(NomeDoCliente.Criar(" Maria Souza ").Valor);
    }

    // É como o pedido em texto procura o cadastro: o nome digitado de qualquer jeito encontra o mesmo.
    [Theory]
    [InlineData("Maria Souza")]
    [InlineData("  maria souza ")]
    [InlineData("MARIA   SOUZA")]
    [InlineData("Maria\tSouza")]
    public void Nomes_que_so_diferem_em_maiusculas_e_espacos_sao_comparados_como_o_mesmo(string nome)
    {
        TextoDeNome.ParaComparar(nome).ShouldBe("maria souza");
    }

    [Fact]
    public void Nomes_com_outras_letras_nao_sao_o_mesmo()
    {
        TextoDeNome.ParaComparar("Maria Sousa").ShouldNotBe(TextoDeNome.ParaComparar("Maria Souza"));
        TextoDeNome.ParaComparar("MariaSouza").ShouldNotBe(TextoDeNome.ParaComparar("Maria Souza"));
        TextoDeNome.ParaComparar("João").ShouldNotBe(TextoDeNome.ParaComparar("Joao"));
    }
}
