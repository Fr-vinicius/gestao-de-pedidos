namespace Pedidos.Application.Pedidos.ProcessarPedido;

/// <summary>O tempo entre o Processando e o Finalizado. O enunciado pede 5 segundos.</summary>
public sealed record EsperaDoProcessamento(TimeSpan Duracao)
{
    public static readonly EsperaDoProcessamento Padrao = new(TimeSpan.FromSeconds(5));
}
