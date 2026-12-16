using System.Diagnostics;
using Npgsql;

namespace Pedidos.Infrastructure.Observabilidade;

/// <summary>
/// Os spans do Npgsql. Só vira span o comando que pertence a um trace: o que roda sem pai (o ciclo do
/// publicador do outbox a cada segundo, o batimento de saúde do worker a cada 5) abriria um trace avulso
/// por execução e esconderia os traces dos pedidos no painel. A abertura de conexão física não tem
/// filtro, e o pool abre conexões fora de qualquer trace: ela fica sem span.
/// </summary>
internal static class RastreamentoDoBanco
{
    public const string Fonte = "Npgsql";

    public static void Configurar(NpgsqlTracingOptionsBuilder rastreio) =>
        rastreio
            .ConfigureCommandFilter(_ => Activity.Current is not null)
            .ConfigureBatchFilter(_ => Activity.Current is not null)
            .EnablePhysicalOpenTracing(false);
}
