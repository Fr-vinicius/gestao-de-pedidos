using Pedidos.Application.Pedidos.Integracao;

namespace Pedidos.Application.Pedidos.TempoReal;

/// <summary>
/// Leva o aviso de mudança de status às telas abertas da conta dona do pedido, e só a elas. Quem lê o
/// aviso da fila entrega aqui; quem segura as conexões abertas implementa. Não espera nenhuma tela: o
/// aviso que não cabe na fila de uma conexão encerra aquela conexão.
/// </summary>
public interface IDistribuidorDeStatus
{
    void Distribuir(OrderStatusChanged aviso);
}
