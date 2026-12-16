using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Tests.Suporte;
using Shouldly;

namespace Pedidos.Domain.Tests.Clientes;

public sealed class ClienteTests
{
    private static readonly ClienteId Id = new(Guid.Parse("0193f6a3-0000-7000-8000-000000000001"));

    [Fact]
    public void Cliente_cadastrado_pertence_a_conta_e_guarda_nome_email_e_data()
    {
        var cliente = Cliente.Cadastrar(Id, Dados.Conta, Dados.Cliente(), Dados.Email(), Dados.Agora);

        cliente.Id.ShouldBe(Id);
        cliente.ContaId.ShouldBe(Dados.Conta);
        cliente.Nome.Valor.ShouldBe("Maria Souza");
        cliente.Email?.Endereco.ShouldBe("maria@exemplo.com");
        cliente.CriadoEm.ShouldBe(Dados.Agora);
    }

    [Fact]
    public void Cliente_pode_ser_cadastrado_sem_email()
    {
        var cliente = Cliente.Cadastrar(Id, Dados.Conta, Dados.Cliente(), null, Dados.Agora);

        cliente.Email.ShouldBeNull();
    }

    [Fact]
    public void Alterar_troca_nome_e_email_e_mantem_conta_e_data_de_cadastro()
    {
        var cliente = Cliente.Cadastrar(Id, Dados.Conta, Dados.Cliente(), null, Dados.Agora);

        cliente.Alterar(Dados.Cliente("Maria S. Lima"), Dados.Email("maria.lima@exemplo.com"));

        cliente.Nome.Valor.ShouldBe("Maria S. Lima");
        cliente.Email?.Endereco.ShouldBe("maria.lima@exemplo.com");
        cliente.ContaId.ShouldBe(Dados.Conta);
        cliente.CriadoEm.ShouldBe(Dados.Agora);
    }

    [Fact]
    public void Alterar_pode_remover_o_email()
    {
        var cliente = Cliente.Cadastrar(Id, Dados.Conta, Dados.Cliente(), Dados.Email(), Dados.Agora);

        cliente.Alterar(Dados.Cliente(), null);

        cliente.Email.ShouldBeNull();
    }
}
