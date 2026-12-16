using Pedidos.Domain.Comum;

namespace Pedidos.Application.Pedidos.CriarPedido;

/// <summary>
/// O pedido já conferido: cliente e produto com exatamente uma das formas cada um (o nome ou o id), e
/// o valor.
/// </summary>
internal sealed record DadosDoPedido(
    NomeDoCliente? Cliente,
    ClienteId? ClienteId,
    NomeDoProduto? Produto,
    ProdutoId? ProdutoId,
    Dinheiro Valor)
{
    public static Resultado<DadosDoPedido> Criar(CriarPedidoComando comando)
    {
        if (FormaDeInformar.Cliente(comando.Cliente, comando.ClienteId) is { Falhou: true } formaDoCliente)
        {
            return formaDoCliente.Erro;
        }

        if (FormaDeInformar.Produto(comando.Produto, comando.ProdutoId) is { Falhou: true } formaDoProduto)
        {
            return formaDoProduto.Erro;
        }

        // Em texto, o nome segue a regra de todo nome. Por id, não há nome para conferir.
        var cliente = comando.Cliente is null ? null : NomeDoCliente.Criar(comando.Cliente);
        if (cliente is { Falhou: true })
        {
            return cliente.Erro;
        }

        var produto = comando.Produto is null ? null : NomeDoProduto.Criar(comando.Produto);
        if (produto is { Falhou: true })
        {
            return produto.Erro;
        }

        if (comando.Valor is null)
        {
            return ErrosDeNome.Obrigatorio;
        }

        var valor = Dinheiro.Criar(comando.Valor.Value);
        if (valor.Falhou)
        {
            return valor.Erro;
        }

        return Resultado.Ok(new DadosDoPedido(
            cliente?.Valor,
            comando.ClienteId is { } clienteId ? new ClienteId(clienteId) : null,
            produto?.Valor,
            comando.ProdutoId is { } produtoId ? new ProdutoId(produtoId) : null,
            valor.Valor));
    }
}
