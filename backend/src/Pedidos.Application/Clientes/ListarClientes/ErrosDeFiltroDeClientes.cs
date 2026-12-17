using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes.ListarClientes;

public static class ErrosDeFiltroDeClientes
{
    public static readonly ErroDeDominio OrdemInvalida = ErroDeDominio.Validacao(
        "cliente.ordem_invalida",
        "Ordem inválida. Use campo:direcao, com nome, email ou criado_em e asc ou desc.");
}
