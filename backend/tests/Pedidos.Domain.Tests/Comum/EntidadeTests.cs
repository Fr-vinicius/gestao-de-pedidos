using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Tests.Suporte;
using Shouldly;

namespace Pedidos.Domain.Tests.Comum;

public sealed class EntidadeTests
{
    private static readonly ClienteId UmId = new(Guid.Parse("0193f6a3-0000-7000-8000-000000000001"));
    private static readonly ClienteId OutroId = new(Guid.Parse("0193f6a3-0000-7000-8000-000000000002"));

    [Fact]
    public void Entidades_com_o_mesmo_id_sao_a_mesma_ainda_que_os_dados_difiram()
    {
        var maria = Cliente.Cadastrar(UmId, Dados.Conta, Dados.Cliente("Maria Souza"), null, Dados.Agora);
        var mariaRenomeada = Cliente.Cadastrar(UmId, Dados.Conta, Dados.Cliente("Maria S. Lima"), null, Dados.Agora);

        maria.ShouldBe(mariaRenomeada);
        maria.GetHashCode().ShouldBe(mariaRenomeada.GetHashCode());
    }

    [Fact]
    public void Entidades_com_ids_diferentes_sao_diferentes_ainda_que_os_dados_sejam_iguais()
    {
        var uma = Cliente.Cadastrar(UmId, Dados.Conta, Dados.Cliente(), null, Dados.Agora);
        var homonima = Cliente.Cadastrar(OutroId, Dados.Conta, Dados.Cliente(), null, Dados.Agora);

        uma.ShouldNotBe(homonima);
    }

    [Fact]
    public void Ids_de_tipos_diferentes_nao_se_confundem_mesmo_com_o_mesmo_valor()
    {
        var valor = Guid.Parse("0193f6a3-0000-7000-8000-000000000001");

        new ClienteId(valor).Equals(new ProdutoId(valor)).ShouldBeFalse();
        new ClienteId(valor).ShouldBe(new ClienteId(valor));
    }
}
