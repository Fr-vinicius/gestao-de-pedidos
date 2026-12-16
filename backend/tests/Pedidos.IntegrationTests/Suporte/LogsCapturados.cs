using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>Guarda tudo o que a API escreve no log, para o teste conferir o que foi (e o que não foi) registrado.</summary>
public sealed class LogsCapturados : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _linhas = new();

    public IReadOnlyCollection<string> Linhas => _linhas;

    public ILogger CreateLogger(string categoryName) => new Registrador(_linhas);

    public void Dispose()
    {
    }

    private sealed class Registrador(ConcurrentQueue<string> linhas) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            linhas.Enqueue($"{logLevel}: {formatter(state, exception)} {exception}");
    }
}
