using Microsoft.EntityFrameworkCore.Migrations;

namespace Pedidos.Infrastructure.Persistencia.Migrations;

/// <summary>
/// A parte da migration inicial escrita à mão: chaves compostas com a conta, índices por expressão,
/// Row Level Security e permissões. Fica separada do arquivo gerado pela ferramenta.
/// </summary>
public partial class Inicial
{
    // Um pedido de uma conta não aponta para o cliente nem para o produto de outra, e a linha do
    // histórico não leva conta diferente da do pedido. RESTRICT: cadastro com pedido não é excluído.
    //
    // As duas chaves do pedido são conferidas no commit (DEFERRABLE INITIALLY DEFERRED). O EF Core não
    // conhece essas chaves, porque cliente e produto são propriedades complexas do pedido, e pode enviar
    // o INSERT do pedido antes do INSERT do cadastro criado na mesma transação. O RESTRICT da exclusão
    // nunca é adiado: excluir cadastro com pedido falha na hora.
    private static void CriarChavesCompostasComAConta(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            ALTER TABLE pedidos.pedidos
                ADD CONSTRAINT fk_pedidos_clientes_conta_id_cliente_id
                    FOREIGN KEY (conta_id, cliente_id) REFERENCES clientes.clientes (conta_id, id)
                    ON DELETE RESTRICT DEFERRABLE INITIALLY DEFERRED,
                ADD CONSTRAINT fk_pedidos_produtos_conta_id_produto_id
                    FOREIGN KEY (conta_id, produto_id) REFERENCES catalogo.produtos (conta_id, id)
                    ON DELETE RESTRICT DEFERRABLE INITIALLY DEFERRED;

            ALTER TABLE pedidos.historico_status_pedido
                ADD CONSTRAINT fk_historico_status_pedido_pedidos_conta_id_pedido_id
                    FOREIGN KEY (conta_id, pedido_id) REFERENCES pedidos.pedidos (conta_id, id);
            """);
    }

    // Servem à busca do pedido em texto, que ignora maiúsculas. Não são únicos: a conta pode ter homônimos.
    private static void CriarIndicesDeBuscaPorNome(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            CREATE INDEX ix_clientes_conta_id_nome ON clientes.clientes (conta_id, lower(nome));
            CREATE INDEX ix_produtos_conta_id_nome ON catalogo.produtos (conta_id, lower(nome));
            """);
    }

    // FORCE faz a política valer também para o dono das tabelas. Sem conta na sessão, a comparação
    // dá nulo e nenhuma linha aparece nem entra: a regra falha fechada.
    private static void LigarRowLevelSecurity(MigrationBuilder migrationBuilder)
    {
        string[] tabelasPorConta =
        [
            "clientes.clientes",
            "catalogo.produtos",
            "pedidos.pedidos",
            "pedidos.historico_status_pedido",
            "plataforma.chaves_idempotencia",
        ];

        foreach (var tabela in tabelasPorConta)
        {
            migrationBuilder.Sql(
                $"""
                ALTER TABLE {tabela} ENABLE ROW LEVEL SECURITY;
                ALTER TABLE {tabela} FORCE ROW LEVEL SECURITY;
                CREATE POLICY isolamento_por_conta ON {tabela}
                    USING (conta_id = nullif(current_setting('app.conta_id', true), '')::uuid)
                    WITH CHECK (conta_id = nullif(current_setting('app.conta_id', true), '')::uuid);
                """);
        }
    }

    // pedidos_app (API e worker) não é dono de nada. Pedido não é excluído, e o histórico só cresce.
    // pedidos_outbox (publicador) só enxerga a tabela do outbox.
    private static void DarPermissoes(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            GRANT USAGE ON SCHEMA identidade, clientes, catalogo, pedidos, plataforma TO pedidos_app;
            GRANT USAGE ON SCHEMA plataforma TO pedidos_outbox;

            GRANT SELECT, INSERT, UPDATE, DELETE ON
                identidade.contas,
                identidade.usuarios,
                identidade.refresh_tokens,
                clientes.clientes,
                catalogo.produtos,
                plataforma.chaves_idempotencia
                TO pedidos_app;
            GRANT SELECT, INSERT, UPDATE ON pedidos.pedidos TO pedidos_app;
            GRANT SELECT, INSERT ON pedidos.historico_status_pedido TO pedidos_app;
            GRANT INSERT ON plataforma.outbox_mensagens TO pedidos_app;
            GRANT SELECT, INSERT ON plataforma.mensagens_processadas TO pedidos_app;

            GRANT SELECT, UPDATE ON plataforma.outbox_mensagens TO pedidos_outbox;
            """);
    }
}
