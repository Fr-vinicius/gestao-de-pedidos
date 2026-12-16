namespace Pedidos.Application.Pedidos.ProcessarPedido;

/// <summary>Como terminou o processamento de uma mensagem que não falhou.</summary>
public enum DesfechoDoProcessamento
{
    /// <summary>O pedido chegou a Finalizado, e a mensagem ficou registrada como processada.</summary>
    Concluido,

    /// <summary>A mensagem já tinha sido concluída antes. Nada mudou.</summary>
    JaProcessada,
}
