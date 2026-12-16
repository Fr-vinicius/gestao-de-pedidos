using Microsoft.EntityFrameworkCore;
using Pedidos.Infrastructure.Persistencia;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Persistencia;

[Collection(ColecaoDeBanco.Nome)]
public sealed class MigrationsTests(BancoFixture banco)
{
    [Fact]
    public async Task Migrations_criam_cada_tabela_no_schema_do_seu_contexto()
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);

        var tabelas = await conexao.ListarAsync<string>(
            """
            select schemaname || '.' || tablename
            from pg_tables
            where schemaname not in ('pg_catalog', 'information_schema')
            order by 1
            """);

        tabelas.ShouldBe(
        [
            "catalogo.produtos",
            "clientes.clientes",
            "identidade.contas",
            "identidade.refresh_tokens",
            "identidade.usuarios",
            "pedidos.historico_status_pedido",
            "pedidos.pedidos",
            "plataforma.__ef_migrations_history",
            "plataforma.chaves_idempotencia",
            "plataforma.mensagens_processadas",
            "plataforma.outbox_mensagens",
        ]);
    }

    [Fact]
    public async Task Nenhuma_tabela_view_sequencia_ou_tipo_fica_no_schema_public()
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);

        var relacoes = await conexao.ListarAsync<string>(
            """
            select c.relname::text
            from pg_class c join pg_namespace n on n.oid = c.relnamespace
            where n.nspname = 'public'
            """);
        var tipos = await conexao.ListarAsync<string>(
            """
            select t.typname::text
            from pg_type t join pg_namespace n on n.oid = t.typnamespace
            where n.nspname = 'public'
            """);

        relacoes.ShouldBeEmpty();
        tipos.ShouldBeEmpty();
    }

    [Fact]
    public async Task Aplicar_as_migrations_de_novo_nao_muda_nada()
    {
        await using var contexto = PedidosDbContextFactory.Criar(banco.ConexaoDoDono);

        await contexto.Database.MigrateAsync();

        (await contexto.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();
        (await contexto.Database.GetAppliedMigrationsAsync()).ShouldBe(contexto.Database.GetMigrations());
        contexto.Database.GetMigrations().Select(migration => migration[15..])
            .ShouldBe(["Inicial", "LimpezaDeChavesVencidas"]);
    }

    [Fact]
    public void Modelo_nao_tem_mudanca_esperando_migration()
    {
        using var contexto = PedidosDbContextFactory.Criar(banco.ConexaoDoDono);

        contexto.Database.HasPendingModelChanges().ShouldBeFalse();
    }
}
