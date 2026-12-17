namespace Pedidos.Api.Middlewares;

/// <summary>Quantas requisições por minuto cada limite aceita, e quantos streams de tempo real ficam abertos ao mesmo tempo. Vêm da configuração, para os testes ajustarem.</summary>
public sealed class OpcoesDeLimites
{
    public const string Secao = "LimitesDeRequisicao";

    public int LoginPorMinuto { get; init; }

    public int CadastroPorMinuto { get; init; }

    public int GeralPorMinuto { get; init; }

    /// <summary>Cada stream aberto segura memória e um registro no distribuidor enquanto durar.</summary>
    public int ConexoesDeTempoRealPorUsuario { get; init; }

    public int PerguntasPorMinuto { get; init; }
}
