namespace Pedidos.Infrastructure.Mensageria;

/// <summary>Onde está o broker e com que credenciais. A senha vem só do ambiente.</summary>
public sealed class OpcoesDoRabbitMq
{
    public const string Secao = "RabbitMQ";

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 5672;

    public string Usuario { get; set; } = string.Empty;

    public string Senha { get; set; } = string.Empty;

    /// <summary>
    /// O tempo de cada fila de retry, na ordem das tentativas: 5, 15 e 45 segundos. O tempo fica gravado
    /// na fila quando ela é declarada, e só os testes o encurtam, num broker só deles.
    /// </summary>
    public IReadOnlyList<TimeSpan> EsperasDeRetry { get; set; } = Topologia.EsperasPadraoDeRetry;
}
