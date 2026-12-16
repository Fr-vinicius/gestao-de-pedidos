using Pedidos.Api.TempoReal;
using Pedidos.Application.Pedidos.Integracao;
using Pedidos.Domain.Comum;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.TempoReal;

/// <summary>A regra do distribuidor, sem broker e sem HTTP: quem recebe cada aviso e quando a conexão sai da lista.</summary>
public sealed class DistribuidorDeStatusTests
{
    private readonly ContaId _contaA = Dados.NovaConta();
    private readonly ContaId _contaB = Dados.NovaConta();

    [Fact]
    public void Aviso_vai_so_para_as_conexoes_da_conta_do_pedido()
    {
        var distribuidor = new DistribuidorDeStatus(DistribuidorDeStatus.AvisosPorConexao);
        var daContaA = distribuidor.Conectar(_contaA);
        var daContaB = distribuidor.Conectar(_contaB);
        var aviso = MensageriaExtensions.NovoAviso(_contaA);

        distribuidor.Distribuir(aviso);

        Recebidos(daContaA).ShouldBe([aviso]);
        Recebidos(daContaB).ShouldBeEmpty();
    }

    [Fact]
    public void Todas_as_conexoes_da_mesma_conta_recebem_o_aviso()
    {
        var distribuidor = new DistribuidorDeStatus(DistribuidorDeStatus.AvisosPorConexao);
        var primeira = distribuidor.Conectar(_contaA);
        var segunda = distribuidor.Conectar(_contaA);
        var aviso = MensageriaExtensions.NovoAviso(_contaA);

        distribuidor.Distribuir(aviso);

        Recebidos(primeira).ShouldBe([aviso]);
        Recebidos(segunda).ShouldBe([aviso]);
        distribuidor.ConexoesAbertas(_contaA).ShouldBe(2);
    }

    [Fact]
    public void Conexao_desconectada_sai_da_lista_e_nao_recebe_mais_avisos()
    {
        var distribuidor = new DistribuidorDeStatus(DistribuidorDeStatus.AvisosPorConexao);
        var conexao = distribuidor.Conectar(_contaA);

        distribuidor.Desconectar(conexao);
        distribuidor.Distribuir(MensageriaExtensions.NovoAviso(_contaA));

        distribuidor.ConexoesAbertas(_contaA).ShouldBe(0);
        conexao.Avisos.Completion.IsCompleted.ShouldBeTrue();
        Recebidos(conexao).ShouldBeEmpty();
    }

    [Fact]
    public void Fila_cheia_encerra_a_conexao_sem_atrapalhar_as_outras_da_conta()
    {
        var distribuidor = new DistribuidorDeStatus(avisosPorConexao: 2);
        var lenta = distribuidor.Conectar(_contaA);
        var emDia = distribuidor.Conectar(_contaA);
        OrderStatusChanged[] avisos = [.. Enumerable.Range(0, 3).Select(_ => MensageriaExtensions.NovoAviso(_contaA))];

        foreach (var aviso in avisos)
        {
            distribuidor.Distribuir(aviso);

            // A conexão em dia lê cada aviso assim que ele chega; a lenta não lê nenhum.
            Recebidos(emDia).ShouldBe([aviso]);
        }

        // A lenta entrega o que coube na fila e termina; a tela reconecta e refaz a consulta completa.
        Recebidos(lenta).ShouldBe(avisos[..2]);
        lenta.Avisos.Completion.IsCompleted.ShouldBeTrue();
        distribuidor.ConexoesAbertas(_contaA).ShouldBe(1);
    }

    [Fact]
    public void Conta_sem_conexao_aberta_nao_guarda_aviso()
    {
        var distribuidor = new DistribuidorDeStatus(DistribuidorDeStatus.AvisosPorConexao);

        distribuidor.Distribuir(MensageriaExtensions.NovoAviso(_contaA));
        var depois = distribuidor.Conectar(_contaA);

        Recebidos(depois).ShouldBeEmpty();
    }

    private static List<OrderStatusChanged> Recebidos(ConexaoDeStatus conexao)
    {
        var recebidos = new List<OrderStatusChanged>();
        while (conexao.Avisos.TryRead(out var aviso))
        {
            recebidos.Add(aviso);
        }

        return recebidos;
    }
}
