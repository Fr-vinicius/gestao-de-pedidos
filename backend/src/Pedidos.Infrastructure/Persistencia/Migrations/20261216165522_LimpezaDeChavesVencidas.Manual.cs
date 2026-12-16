using Microsoft.EntityFrameworkCore.Migrations;

namespace Pedidos.Infrastructure.Persistencia.Migrations;

/// <summary>
/// A limpeza das Idempotency-Keys vencidas de todas as contas. A tabela tem RLS forçado, que vale até
/// para o dono, e o worker (pedidos_app) só enxerga a conta da sessão. Quem apaga é uma função com os
/// direitos do dono, e duas políticas só para o dono deixam essa função ver e apagar uma coisa: linha
/// com a validade no passado, de qualquer conta. O worker só pode chamar a função.
/// </summary>
public partial class LimpezaDeChavesVencidas
{
    private static void CriarLimpezaDasChavesVencidas(MigrationBuilder migrationBuilder)
    {
        // O DELETE com WHERE também lê a linha, e por isso precisa da política de leitura além da de exclusão.
        migrationBuilder.Sql(
            """
            CREATE POLICY limpeza_de_chaves_vencidas_leitura ON plataforma.chaves_idempotencia
                FOR SELECT TO pedidos_owner
                USING (expira_em < now());
            CREATE POLICY limpeza_de_chaves_vencidas ON plataforma.chaves_idempotencia
                FOR DELETE TO pedidos_owner
                USING (expira_em < now());
            """);

        // SECURITY DEFINER roda com os direitos do dono. O search_path fixo impede que quem chama troque
        // a tabela ou a função now() por uma sua. O horário é o do banco: quem chama não escolhe o que venceu.
        migrationBuilder.Sql(
            """
            CREATE FUNCTION plataforma.apagar_chaves_idempotencia_vencidas() RETURNS integer
                LANGUAGE sql
                SECURITY DEFINER
                SET search_path = pg_catalog, pg_temp
            AS $$
                WITH apagadas AS (
                    DELETE FROM plataforma.chaves_idempotencia
                    WHERE expira_em < now()
                    RETURNING 1
                )
                SELECT count(*)::integer FROM apagadas;
            $$;

            REVOKE ALL ON FUNCTION plataforma.apagar_chaves_idempotencia_vencidas() FROM PUBLIC;
            GRANT EXECUTE ON FUNCTION plataforma.apagar_chaves_idempotencia_vencidas() TO pedidos_app;
            """);
    }

    private static void RemoverLimpezaDasChavesVencidas(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DROP FUNCTION plataforma.apagar_chaves_idempotencia_vencidas();
            DROP POLICY limpeza_de_chaves_vencidas ON plataforma.chaves_idempotencia;
            DROP POLICY limpeza_de_chaves_vencidas_leitura ON plataforma.chaves_idempotencia;
            """);
    }
}
