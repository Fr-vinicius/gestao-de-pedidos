using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Pedidos.ListarPedidos;

/// <summary>
/// Os filtros e a ordem da lista de pedidos, já conferidos. Filtro em branco é filtro ausente. A busca
/// procura o trecho no nome do cliente e no do produto guardados no pedido, sem diferenciar maiúsculas.
/// </summary>
public sealed record FiltroDePedidos
{
    private FiltroDePedidos(StatusDoPedido? status, string? trecho, OrdemDePedidos ordem)
    {
        Status = status;
        Trecho = trecho;
        Ordem = ordem;
    }

    public StatusDoPedido? Status { get; }

    public string? Trecho { get; }

    public OrdemDePedidos Ordem { get; }

    public static Resultado<FiltroDePedidos> Criar(string? status, string? busca, string? ordem)
    {
        if (ValidarStatus(status) is { Falhou: true } statusInvalido)
        {
            return statusInvalido.Erro;
        }

        var ordemConferida = OrdemDePedidos.Criar(ordem);
        if (ordemConferida.Falhou)
        {
            return ordemConferida.Erro;
        }

        return Resultado.Ok(new FiltroDePedidos(
            string.IsNullOrWhiteSpace(status) ? null : Enum.Parse<StatusDoPedido>(status),
            FiltroPorNome.De(busca, nome: null).Trecho,
            ordemConferida.Valor));
    }

    /// <summary>Só a grafia do enunciado é aceita: "pendente" e "1" não são status.</summary>
    public static Resultado ValidarStatus(string? status) =>
        string.IsNullOrWhiteSpace(status) || Enum.GetNames<StatusDoPedido>().Contains(status, StringComparer.Ordinal)
            ? Resultado.Ok()
            : Resultado.Falha(ErrosDeFiltroDePedidos.StatusInvalido);
}
