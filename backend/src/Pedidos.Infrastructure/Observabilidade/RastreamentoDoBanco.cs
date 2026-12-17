using System.Diagnostics;
using Npgsql;

namespace Pedidos.Infrastructure.Observabilidade;

/// <summary>
/// Os spans do Npgsql. Só vira span o comando que pertence a um trace: o que roda sem pai (o ciclo do
/// publicador do outbox a cada segundo, o batimento de saúde do worker a cada 5) abriria um trace avulso
/// por execução e esconderia os traces dos pedidos no painel. A abertura de conexão física não tem
/// filtro, e o pool abre conexões fora de qualquer trace: ela fica sem span.
/// O span sai sem o usuário do banco: o Npgsql o põe no nome da fonte de dados, que é a connection string
/// sem a senha. O servidor, a porta e o banco continuam nos atributos próprios.
/// </summary>
internal static class RastreamentoDoBanco
{
    public const string Fonte = "Npgsql";

    private const string AtributoDaFonteDeDados = "db.npgsql.data_source";

    public static void Configurar(NpgsqlTracingOptionsBuilder rastreio) =>
        rastreio
            .ConfigureCommandFilter(_ => Activity.Current is not null)
            .ConfigureBatchFilter(_ => Activity.Current is not null)
            .ConfigureCommandEnrichmentCallback((span, _) => SemFonteDeDados(span))
            .ConfigureBatchEnrichmentCallback((span, _) => SemFonteDeDados(span))
            .EnablePhysicalOpenTracing(false);

    private static void SemFonteDeDados(Activity span) => span.SetTag(AtributoDaFonteDeDados, null);
}
