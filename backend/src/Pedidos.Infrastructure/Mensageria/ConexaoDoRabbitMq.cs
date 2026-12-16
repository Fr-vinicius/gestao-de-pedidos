using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// A conexão do processo com o broker, uma só e aberta na primeira vez que alguém precisa dela. Depois
/// de aberta, quem a refaz quando o broker cai e volta é a recuperação automática do cliente, que
/// também reabre os canais, redeclara a topologia e religa os consumidores.
/// </summary>
public sealed class ConexaoDoRabbitMq(IOptions<OpcoesDoRabbitMq> opcoes, IHostEnvironment ambiente) : IAsyncDisposable
{
    // Sem resposta nesse prazo, o broker conta como fora do ar, e quem pediu a conexão tenta no próximo ciclo.
    private static readonly TimeSpan PrazoParaConectar = TimeSpan.FromSeconds(5);

    private readonly SemaphoreSlim _abertura = new(1, 1);
    private IConnection? _conexao;

    /// <summary>Aberta e utilizável agora. Durante a recuperação automática, não está.</summary>
    public bool EstaAberta => _conexao?.IsOpen == true;

    public async Task<IConnection> ObterAsync(CancellationToken cancellationToken)
    {
        if (_conexao is { } existente)
        {
            return existente;
        }

        await _abertura.WaitAsync(cancellationToken);
        try
        {
            if (_conexao is null)
            {
                var configuracao = opcoes.Value;
                var fabrica = new ConnectionFactory
                {
                    HostName = configuracao.Host,
                    Port = configuracao.Port,
                    UserName = configuracao.Usuario,
                    Password = configuracao.Senha,
                    ClientProvidedName = ambiente.ApplicationName,
                    AutomaticRecoveryEnabled = true,
                    TopologyRecoveryEnabled = true,
                    RequestedConnectionTimeout = PrazoParaConectar,
                };

                _conexao = await fabrica.CreateConnectionAsync(cancellationToken);
            }

            return _conexao;
        }
        finally
        {
            _abertura.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_conexao is { } conexao)
        {
            await conexao.DisposeAsync();
        }

        _abertura.Dispose();
    }
}
