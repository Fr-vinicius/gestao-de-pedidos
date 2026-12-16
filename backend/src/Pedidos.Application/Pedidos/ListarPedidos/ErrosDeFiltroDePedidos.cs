using Pedidos.Domain.Comum;

namespace Pedidos.Application.Pedidos.ListarPedidos;

public static class ErrosDeFiltroDePedidos
{
    public static readonly ErroDeDominio StatusInvalido = ErroDeDominio.Validacao(
        "pedido.status_invalido",
        "Status inválido. Use Pendente, Processando ou Finalizado.");

    public static readonly ErroDeDominio OrdemInvalida = ErroDeDominio.Validacao(
        "pedido.ordem_invalida",
        "Ordem inválida. Use campo:direcao, com data_criacao, valor, cliente ou produto e asc ou desc.");
}
