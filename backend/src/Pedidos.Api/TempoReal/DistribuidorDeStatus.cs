using Pedidos.Application.Pedidos.Integracao;
using Pedidos.Application.Pedidos.TempoReal;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.TempoReal;

/// <summary>
/// As conexões de tempo real abertas nesta instância, agrupadas por conta. Cada aviso vai só às conexões
/// da conta dona do pedido. Conexão que não acompanha os avisos (a fila dela encheu) é encerrada e sai da
/// lista: a tela reconecta e refaz a consulta completa, em vez de a API guardar avisos sem limite.
/// </summary>
public sealed class DistribuidorDeStatus(int avisosPorConexao) : IDistribuidorDeStatus
{
    /// <summary>Quantos avisos esperam, no máximo, para ser escritos numa conexão.</summary>
    public const int AvisosPorConexao = 100;

    private readonly Lock _trava = new();
    private readonly Dictionary<ContaId, List<ConexaoDeStatus>> _porConta = [];

    public ConexaoDeStatus Conectar(ContaId conta)
    {
        var conexao = new ConexaoDeStatus(conta, avisosPorConexao);

        lock (_trava)
        {
            if (!_porConta.TryGetValue(conta, out var daConta))
            {
                daConta = [];
                _porConta[conta] = daConta;
            }

            daConta.Add(conexao);
        }

        return conexao;
    }

    /// <summary>Tira a conexão da lista e a encerra. Chamar de novo não muda nada.</summary>
    public void Desconectar(ConexaoDeStatus conexao)
    {
        lock (_trava)
        {
            Remover(conexao);
        }

        conexao.Encerrar();
    }

    public int ConexoesAbertas(ContaId conta)
    {
        lock (_trava)
        {
            return _porConta.TryGetValue(conta, out var daConta) ? daConta.Count : 0;
        }
    }

    public void Distribuir(OrderStatusChanged aviso)
    {
        var conta = new ContaId(aviso.ContaId);

        lock (_trava)
        {
            if (!_porConta.TryGetValue(conta, out var daConta))
            {
                return;
            }

            foreach (var conexao in daConta.ToList())
            {
                if (!conexao.Enfileirar(aviso))
                {
                    conexao.Encerrar();
                    Remover(conexao);
                }
            }
        }
    }

    // Conta sem conexão sai do dicionário: nada fica na memória depois que a última tela fecha.
    private void Remover(ConexaoDeStatus conexao)
    {
        if (_porConta.TryGetValue(conexao.Conta, out var daConta) && daConta.Remove(conexao) && daConta.Count == 0)
        {
            _porConta.Remove(conexao.Conta);
        }
    }
}
