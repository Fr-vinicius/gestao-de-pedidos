using System.Diagnostics;

namespace Pedidos.Application.Comum;

/// <summary>
/// A fonte dos spans dos casos de uso e os nomes dos atributos que spans e logs deste sistema usam.
/// É do próprio .NET: a aplicação não conhece o OpenTelemetry, e quem escolhe para onde os spans vão
/// é a infraestrutura. Sem ninguém ouvindo, nenhum span é criado.
/// </summary>
public static class Rastreamento
{
    public const string Fonte = "Pedidos.Application";

    public const string ContaId = "conta_id";
    public const string PedidoId = "pedido_id";

    internal static readonly ActivitySource Atividades = new(Fonte);
}
