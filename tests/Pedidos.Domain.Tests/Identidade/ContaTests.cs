using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;
using Pedidos.Domain.Tests.Suporte;
using Shouldly;

namespace Pedidos.Domain.Tests.Identidade;

public sealed class ContaTests
{
    [Fact]
    public void Conta_e_criada_com_o_nome_sem_espacos_nas_pontas()
    {
        var conta = Conta.Criar(Dados.Conta, "  Loja da Maria ", Dados.Agora).Valor;

        conta.Id.ShouldBe(Dados.Conta);
        conta.Nome.ShouldBe("Loja da Maria");
        conta.CriadaEm.ShouldBe(Dados.Agora);
    }

    [Fact]
    public void Conta_sem_nome_e_recusada()
    {
        Conta.Criar(Dados.Conta, "", Dados.Agora).Erro.ShouldBe(ErrosDeNome.Obrigatorio);
    }

    [Fact]
    public void Conta_com_nome_longo_demais_e_recusada()
    {
        var longo = new string('a', TextoDeNome.TamanhoMaximo + 1);

        Conta.Criar(Dados.Conta, longo, Dados.Agora).Erro.ShouldBe(ErrosDeNome.MuitoLongo);
    }
}
