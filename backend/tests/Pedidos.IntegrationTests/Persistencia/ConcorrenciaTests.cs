using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pedidos.Domain.Comum;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Persistencia;

[Collection(ColecaoDeBanco.Nome)]
public sealed class ConcorrenciaTests(BancoFixture banco)
{
    private static readonly DateTimeOffset UmSegundoDepois = Dados.Agora.AddSeconds(1);

    [Fact]
    public async Task Gravar_pedido_que_outra_transacao_alterou_depois_da_leitura_gera_conflito_de_concorrencia()
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());

        await using var sessao = banco.AbrirSessao(venda.Conta);
        var pedido = await sessao.Contexto.Pedidos.SingleAsync(p => p.Id == venda.Pedido.Id);

        // Outra transação regrava a linha entre a leitura e a gravação desta sessão: o xmin muda.
        await using (var outraTransacao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, venda.Conta))
        {
            var regravadas = await outraTransacao.ExecutarAsync(
                "update pedidos.pedidos set atualizado_em = atualizado_em where id = @id",
                ("id", venda.Pedido.Id.Valor));
            regravadas.ShouldBe(1);
        }

        pedido.IniciarProcessamento(UmSegundoDepois);
        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => sessao.Contexto.SaveChangesAsync());

        (await EstadoGravadoAsync(venda.Pedido.Id)).ShouldBe(("Pendente", 1, 1));
    }

    [Fact]
    public async Task De_duas_sessoes_que_fazem_a_mesma_transicao_so_a_primeira_grava()
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());

        await using var primeira = banco.AbrirSessao(venda.Conta);
        await using var segunda = banco.AbrirSessao(venda.Conta);
        var pedidoDaPrimeira = await primeira.Contexto.Pedidos.SingleAsync(p => p.Id == venda.Pedido.Id);
        var pedidoDaSegunda = await segunda.Contexto.Pedidos.SingleAsync(p => p.Id == venda.Pedido.Id);

        pedidoDaPrimeira.IniciarProcessamento(UmSegundoDepois);
        pedidoDaSegunda.IniciarProcessamento(UmSegundoDepois);
        await primeira.Contexto.SaveChangesAsync();
        var erro = await Should.ThrowAsync<DbUpdateException>(() => segunda.Contexto.SaveChangesAsync());

        // Aqui quem barra primeiro é o UNIQUE do histórico: o EF Core envia o INSERT do histórico antes do
        // UPDATE do pedido, que é onde o xmin seria conferido.
        var erroDoBanco = erro.InnerException.ShouldBeOfType<PostgresException>();
        erroDoBanco.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
        erroDoBanco.ConstraintName.ShouldBe("ix_historico_status_pedido_pedido_id_status_novo");
        (await EstadoGravadoAsync(venda.Pedido.Id)).ShouldBe(("Processando", 2, 2));
    }

    private async Task<(string Status, long LinhasDoHistorico, long Mensagens)> EstadoGravadoAsync(PedidoId pedido)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);

        var status = await conexao.UmAsync<string>("select status from pedidos.pedidos where id = @id", ("id", pedido.Valor));
        var historico = await conexao.UmAsync<long>(
            "select count(*) from pedidos.historico_status_pedido where pedido_id = @id",
            ("id", pedido.Valor));
        var mensagens = await conexao.UmAsync<long>(
            "select count(*) from plataforma.outbox_mensagens where correlation_id = @id",
            ("id", pedido.Valor));

        return (status, historico, mensagens);
    }
}
