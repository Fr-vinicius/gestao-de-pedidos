using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Pedidos;

/// <summary>
/// Venda de um produto para um cliente. É a raiz do agregado: o status e o histórico só mudam por
/// aqui, sempre na ordem Pendente, Processando, Finalizado. Depois de criado, o pedido não é editado
/// nem apagado.
/// </summary>
public sealed class Pedido : RaizDeAgregado<PedidoId>
{
    private readonly List<AlteracaoDeStatus> _historico = [];

    private Pedido(
        PedidoId id,
        ContaId contaId,
        ClienteDoPedido cliente,
        ProdutoDoPedido produto,
        Dinheiro valor,
        DateTimeOffset dataCriacao)
        : base(id)
    {
        ContaId = contaId;
        Cliente = cliente;
        Produto = produto;
        Valor = valor;
        Status = StatusDoPedido.Pendente;
        DataCriacao = dataCriacao;
        AtualizadoEm = dataCriacao;
    }

    // Só a leitura do banco passa por aqui: o mapeamento não liga Cliente e Produto a parâmetro de construtor e preenche os campos depois.
#pragma warning disable CS8618
    private Pedido()
        : base(default)
    {
    }
#pragma warning restore CS8618

    public ContaId ContaId { get; }

    public ClienteDoPedido Cliente { get; }

    public ProdutoDoPedido Produto { get; }

    public Dinheiro Valor { get; }

    public StatusDoPedido Status { get; private set; }

    public DateTimeOffset DataCriacao { get; }

    public DateTimeOffset AtualizadoEm { get; private set; }

    /// <summary>
    /// As linhas do histórico, sempre na ordem dos status. A ordem sai daqui, e não de quem carrega
    /// o pedido: o banco devolve as linhas em qualquer ordem.
    /// </summary>
    public IReadOnlyList<AlteracaoDeStatus> Historico => [.. _historico.OrderBy(linha => linha.StatusNovo)];

    public static Pedido Criar(
        PedidoId id,
        ContaId contaId,
        ClienteDoPedido cliente,
        ProdutoDoPedido produto,
        Dinheiro valor,
        DateTimeOffset agora)
    {
        var pedido = new Pedido(id, contaId, cliente, produto, valor, agora);

        pedido._historico.Add(new AlteracaoDeStatus(null, StatusDoPedido.Pendente, agora));
        pedido.Registrar(new PedidoCriado(id, contaId, valor, agora));

        return pedido;
    }

    public Resultado<Transicao> IniciarProcessamento(DateTimeOffset agora) =>
        MudarStatus(de: StatusDoPedido.Pendente, para: StatusDoPedido.Processando, agora);

    public Resultado<Transicao> Finalizar(DateTimeOffset agora) =>
        MudarStatus(de: StatusDoPedido.Processando, para: StatusDoPedido.Finalizado, agora);

    private Resultado<Transicao> MudarStatus(StatusDoPedido de, StatusDoPedido para, DateTimeOffset agora)
    {
        if (Status == para)
        {
            return Resultado.Ok(Transicao.JaEstavaNesteStatus);
        }

        if (Status != de)
        {
            return ErrosDePedido.TransicaoInvalida(Status, para);
        }

        Status = para;
        AtualizadoEm = agora;
        _historico.Add(new AlteracaoDeStatus(de, para, agora));
        Registrar(new StatusDoPedidoAlterado(Id, ContaId, de, para, Cliente.Nome, Produto.Nome, agora));

        return Resultado.Ok(Transicao.Aplicada);
    }
}
