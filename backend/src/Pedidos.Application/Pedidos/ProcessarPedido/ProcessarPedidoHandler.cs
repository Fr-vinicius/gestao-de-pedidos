using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Pedidos.ProcessarPedido;

/// <summary>
/// Leva o pedido de Pendente a Processando e, depois da espera, a Finalizado, em duas gravações. A
/// mesma mensagem entregue de novo não repete nada: a mensagem concluída é reconhecida pelo registro,
/// e a transição já feita é reconhecida pelo próprio pedido.
/// </summary>
public sealed class ProcessarPedidoHandler(
    IContaAtual contaAtual,
    IPedidoRepository pedidos,
    IMensagensProcessadas mensagensProcessadas,
    IUnidadeDeTrabalho unidadeDeTrabalho,
    EsperaDoProcessamento espera,
    TimeProvider relogio)
{
    public const string Consumidor = "processar-pedido";

    public async Task<Resultado<DesfechoDoProcessamento>> ExecutarAsync(
        ProcessarPedidoComando comando,
        CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return ErrosDeSessao.Invalida;
        }

        if (await mensagensProcessadas.JaProcessadaAsync(Consumidor, comando.MessageId, cancellationToken))
        {
            return Resultado.Ok(DesfechoDoProcessamento.JaProcessada);
        }

        // Pedido de outra conta não aparece: é o mesmo erro de um pedido que não existe.
        var pedido = await pedidos.ObterPorIdAsync(comando.PedidoId, cancellationToken);
        if (pedido is null)
        {
            return ErrosDePedido.NaoEncontrado;
        }

        // Pedido que já estava em Processando é a retomada de uma entrega interrompida na espera: segue.
        var processando = pedido.IniciarProcessamento(relogio.GetUtcNow());
        if (processando.Falhou)
        {
            return processando.Erro;
        }

        // A mensagem ainda não é registrada aqui. Se o worker cair durante a espera, a reentrega
        // precisa passar por este caso de uso de novo para chegar ao Finalizado.
        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        await Task.Delay(espera.Duracao, relogio, cancellationToken);

        var finalizado = pedido.Finalizar(relogio.GetUtcNow());
        if (finalizado.Falhou)
        {
            return finalizado.Erro;
        }

        mensagensProcessadas.Registrar(Consumidor, comando.MessageId, relogio.GetUtcNow());
        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        return Resultado.Ok(DesfechoDoProcessamento.Concluido);
    }
}
