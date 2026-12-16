namespace Pedidos.Api.Middlewares;

/// <summary>Quantas requisições por minuto cada limite aceita. Vêm da configuração, para os testes ajustarem.</summary>
public sealed class OpcoesDeLimites
{
    public const string Secao = "LimitesDeRequisicao";

    public int LoginPorMinuto { get; init; }

    public int CadastroPorMinuto { get; init; }

    public int GeralPorMinuto { get; init; }
}
