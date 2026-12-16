using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Pedidos.Domain.Comum;
using Pedidos.Infrastructure.Persistencia.Plataforma;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Persistencia;

[Collection(ColecaoDeBanco.Nome)]
public sealed class LimpezaDeChavesVencidasTests(BancoFixture banco)
{
    [Fact]
    public async Task Limpeza_apaga_as_chaves_vencidas_de_todas_as_contas_e_deixa_as_que_ainda_valem()
    {
        var primeira = Dados.NovaConta();
        var segunda = Dados.NovaConta();
        var vencidaDaPrimeira = await GravarChaveAsync(primeira, vencida: true);
        var validaDaPrimeira = await GravarChaveAsync(primeira, vencida: false);
        var vencidaDaSegunda = await GravarChaveAsync(segunda, vencida: true);
        var validaDaSegunda = await GravarChaveAsync(segunda, vencida: false);

        // O worker roda sem conta na sessão, com o usuário da aplicação, como no compose.
        await using var sessao = banco.AbrirSessao(conta: null);
        var limpeza = new LimpezaDeChavesVencidas(
            sessao.Porta<IServiceScopeFactory>(),
            TimeProvider.System,
            NullLogger<LimpezaDeChavesVencidas>.Instance);

        (await limpeza.LimparAsync(CancellationToken.None)).ShouldBeGreaterThanOrEqualTo(2);

        (await ChavesQueSobraramAsync(vencidaDaPrimeira, validaDaPrimeira, vencidaDaSegunda, validaDaSegunda))
            .ShouldBe([validaDaPrimeira, validaDaSegunda], ignoreOrder: true);
    }

    [Fact]
    public async Task Pela_aplicacao_a_chave_vencida_de_outra_conta_continua_invisivel_e_nao_e_apagada()
    {
        var dona = Dados.NovaConta();
        var vencida = await GravarChaveAsync(dona, vencida: true);

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, Dados.NovaConta());
        (await conexao.ExecutarAsync("delete from plataforma.chaves_idempotencia where chave = @chave", ("chave", vencida)))
            .ShouldBe(0);

        (await ChavesQueSobraramAsync(vencida)).ShouldBe([vencida]);
    }

    [Fact]
    public async Task So_o_usuario_da_aplicacao_pode_chamar_a_funcao_de_limpeza()
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoPublicador);

        var erro = await Should.ThrowAsync<PostgresException>(
            () => conexao.ExecutarAsync("select plataforma.apagar_chaves_idempotencia_vencidas()"));

        erro.SqlState.ShouldBe(PostgresErrorCodes.InsufficientPrivilege);
    }

    // Gravada por fora da aplicação, com o superusuário, para a validade poder estar no passado.
    private async Task<Guid> GravarChaveAsync(ContaId conta, bool vencida)
    {
        var chave = Guid.NewGuid();
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        await conexao.ExecutarAsync(
            """
            insert into plataforma.chaves_idempotencia (conta_id, chave, rota, hash_requisicao, situacao, criada_em, expira_em)
            values (@conta, @chave, '/customers', 'hash', 'Concluida', now() - interval '2 days', now() + @validade)
            """,
            ("conta", conta.Valor),
            ("chave", chave),
            ("validade", vencida ? TimeSpan.FromHours(-1) : TimeSpan.FromHours(1)));

        return chave;
    }

    private async Task<List<Guid>> ChavesQueSobraramAsync(params Guid[] chaves)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        return await conexao.ListarAsync<Guid>(
            "select chave from plataforma.chaves_idempotencia where chave = any(@chaves)",
            ("chaves", chaves));
    }
}
