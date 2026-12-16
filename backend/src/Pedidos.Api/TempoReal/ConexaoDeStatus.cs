using System.Threading.Channels;
using Pedidos.Application.Pedidos.Integracao;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.TempoReal;

/// <summary>
/// Um stream aberto: a fila dos avisos à espera de serem escritos para aquela tela. A fila tem tamanho
/// fixo, para um cliente lento não fazer a memória da API crescer sem fim.
/// </summary>
public sealed class ConexaoDeStatus
{
    private readonly Channel<OrderStatusChanged> _avisos;

    internal ConexaoDeStatus(ContaId conta, int capacidade)
    {
        Conta = conta;
        _avisos = Channel.CreateBounded<OrderStatusChanged>(new BoundedChannelOptions(capacidade)
        {
            SingleReader = true,
            FullMode = BoundedChannelFullMode.Wait,
        });
    }

    /// <summary>A conta do token que abriu o stream. Só avisos dela entram na fila.</summary>
    public ContaId Conta { get; }

    /// <summary>Termina quando a conexão é encerrada, depois de entregar o que já estava na fila.</summary>
    public ChannelReader<OrderStatusChanged> Avisos => _avisos.Reader;

    /// <summary>Falso quando a fila está cheia: o aviso não entra, e nada espera.</summary>
    internal bool Enfileirar(OrderStatusChanged aviso) => _avisos.Writer.TryWrite(aviso);

    internal void Encerrar() => _avisos.Writer.TryComplete();
}
