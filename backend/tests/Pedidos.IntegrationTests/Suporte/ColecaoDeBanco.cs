namespace Pedidos.IntegrationTests.Suporte;

/// <summary>Os testes desta coleção dividem um Postgres só, e por isso cada um cria as próprias contas.</summary>
[CollectionDefinition(Nome)]
public sealed class ColecaoDeBanco : ICollectionFixture<BancoFixture>
{
    public const string Nome = "banco";
}
