using Npgsql;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Persistencia;

[Collection(ColecaoDeBanco.Nome)]
public sealed class PermissoesTests(BancoFixture banco)
{
    [Fact]
    public async Task Usuario_da_aplicacao_nao_ignora_o_rls_nem_e_superusuario()
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);

        var privilegiados = await conexao.ListarAsync<string>(
            """
            select rolname::text from pg_roles
            where rolname in ('pedidos_owner', 'pedidos_app', 'pedidos_outbox') and (rolbypassrls or rolsuper)
            """);

        privilegiados.ShouldBeEmpty();
    }

    [Fact]
    public async Task Todas_as_tabelas_sao_do_usuario_dono_e_nenhuma_e_da_aplicacao()
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);

        var donos = await conexao.ListarAsync<string>(
            """
            select distinct tableowner::text from pg_tables
            where schemaname in ('identidade', 'clientes', 'catalogo', 'pedidos', 'plataforma')
            """);

        donos.ShouldBe(["pedidos_owner"]);
    }

    [Fact]
    public async Task Publicador_le_e_atualiza_o_outbox()
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoPublicador);

        var atualizadas = await conexao.ExecutarAsync(
            "update plataforma.outbox_mensagens set tentativas = tentativas + 1 where correlation_id = @pedido",
            ("pedido", venda.Pedido.Id.Valor));
        var tentativas = await conexao.UmAsync<int>(
            "select tentativas from plataforma.outbox_mensagens where correlation_id = @pedido",
            ("pedido", venda.Pedido.Id.Valor));

        atualizadas.ShouldBe(1);
        tentativas.ShouldBe(1);
    }

    [Theory]
    [InlineData("select count(*) from pedidos.pedidos")]
    [InlineData("select count(*) from clientes.clientes")]
    [InlineData("select count(*) from identidade.usuarios")]
    [InlineData("select count(*) from plataforma.chaves_idempotencia")]
    [InlineData("delete from plataforma.outbox_mensagens")]
    [InlineData("insert into plataforma.outbox_mensagens (id) values (gen_random_uuid())")]
    public Task Publicador_nao_alcanca_nada_alem_de_ler_e_atualizar_o_outbox(string sql) =>
        DeveSerNegadoAsync(banco.ConexaoDoPublicador, sql);

    [Theory]
    [InlineData("delete from pedidos.pedidos")]
    [InlineData("delete from pedidos.historico_status_pedido")]
    [InlineData("update pedidos.historico_status_pedido set status_novo = 'Finalizado'")]
    [InlineData("select count(*) from plataforma.outbox_mensagens")]
    [InlineData("update plataforma.outbox_mensagens set tentativas = 0")]
    [InlineData("delete from plataforma.mensagens_processadas")]
    [InlineData("select count(*) from plataforma.__ef_migrations_history")]
    [InlineData("create table public.intrusa (id int)")]
    [InlineData("create table pedidos.intrusa (id int)")]
    [InlineData("alter table pedidos.pedidos disable row level security")]
    public Task Aplicacao_nao_exclui_pedido_nao_le_o_outbox_e_nao_mexe_na_estrutura(string sql) =>
        DeveSerNegadoAsync(banco.ConexaoDaAplicacao, sql);

    [Fact]
    public async Task Usuario_dono_nao_cria_nada_no_schema_public()
    {
        await DeveSerNegadoAsync(banco.ConexaoDoDono, "create table public.intrusa (id int)");
    }

    private async Task DeveSerNegadoAsync(string connectionString, string sql)
    {
        await using var conexao = await banco.AbrirConexaoAsync(connectionString);

        var erro = await Should.ThrowAsync<PostgresException>(() => conexao.ExecutarAsync(sql));

        erro.SqlState.ShouldBe(PostgresErrorCodes.InsufficientPrivilege);
    }
}
