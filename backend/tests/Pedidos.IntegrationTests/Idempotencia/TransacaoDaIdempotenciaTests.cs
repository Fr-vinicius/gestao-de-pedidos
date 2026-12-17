using Pedidos.Application.Clientes;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Idempotencia;

/// <summary>
/// A chave, o que o caso de uso grava e a resposta guardada são confirmados juntos, ou nada é, e o que
/// espera a confirmação só roda quando ela acontece. Aqui as portas são chamadas como o filtro e o caso
/// de uso chamam, e o banco é conferido por outra conexão.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class TransacaoDaIdempotenciaTests(BancoFixture banco)
{
    private const string Rota = "POST /customers";
    private const string Hash = "hash-da-requisicao";

    private static readonly RespostaGuardada Resposta = new(201, """{"id":"um"}""", "/customers/um");

    [Fact]
    public async Task Enquanto_a_chave_esta_reservada_o_caso_de_uso_grava_mas_nada_e_confirmado()
    {
        var conta = Dados.NovaConta();
        var chave = Guid.NewGuid();
        await using var sessao = banco.AbrirSessao(conta);

        var reserva = await sessao.Porta<IRegistroDeIdempotencia>().ReservarAsync(chave, Rota, Hash, CancellationToken.None);
        await CadastrarClienteAsync(sessao, conta);

        reserva.Valor.RespostaGuardada.ShouldBeNull();
        (await LinhasConfirmadasAsync(conta)).ShouldBe((Chaves: 0, Clientes: 0));
    }

    [Fact]
    public async Task Guardar_a_resposta_confirma_de_uma_vez_a_chave_a_resposta_e_o_que_o_caso_de_uso_gravou()
    {
        var conta = Dados.NovaConta();
        var chave = Guid.NewGuid();
        await using var sessao = banco.AbrirSessao(conta);
        var registro = sessao.Porta<IRegistroDeIdempotencia>();

        await registro.ReservarAsync(chave, Rota, Hash, CancellationToken.None);
        await CadastrarClienteAsync(sessao, conta);
        await registro.GuardarRespostaAsync(Resposta, CancellationToken.None);

        (await LinhasConfirmadasAsync(conta)).ShouldBe((Chaves: 1, Clientes: 1));

        await using var outraSessao = banco.AbrirSessao(conta);
        var repetida = await outraSessao.Porta<IRegistroDeIdempotencia>().ReservarAsync(chave, Rota, Hash, CancellationToken.None);
        repetida.Valor.RespostaGuardada.ShouldBe(Resposta);
    }

    // O corpo volta letra por letra, com o espaço em branco de quando foi gerado, e a resposta sem
    // Location volta sem Location.
    [Fact]
    public async Task Resposta_guardada_volta_como_foi_enviada()
    {
        var conta = Dados.NovaConta();
        var chave = Guid.NewGuid();
        var semLocation = new RespostaGuardada(200, """{ "nome" : "Maria",  "valor": 10.50 }""", Location: null);

        await using (var sessao = banco.AbrirSessao(conta))
        {
            var registro = sessao.Porta<IRegistroDeIdempotencia>();
            await registro.ReservarAsync(chave, Rota, Hash, CancellationToken.None);
            await registro.GuardarRespostaAsync(semLocation, CancellationToken.None);
        }

        await using var outraSessao = banco.AbrirSessao(conta);
        var repetida = await outraSessao.Porta<IRegistroDeIdempotencia>().ReservarAsync(chave, Rota, Hash, CancellationToken.None);
        repetida.Valor.RespostaGuardada.ShouldBe(semLocation);
    }

    [Fact]
    public async Task Liberar_desfaz_a_chave_e_o_que_o_caso_de_uso_gravou_e_a_chave_fica_livre()
    {
        var conta = Dados.NovaConta();
        var chave = Guid.NewGuid();

        await using (var sessao = banco.AbrirSessao(conta))
        {
            var registro = sessao.Porta<IRegistroDeIdempotencia>();
            await registro.ReservarAsync(chave, Rota, Hash, CancellationToken.None);
            await CadastrarClienteAsync(sessao, conta);
            await registro.LiberarAsync(CancellationToken.None);

            (await LinhasConfirmadasAsync(conta)).ShouldBe((Chaves: 0, Clientes: 0));
        }

        await using var outraSessao = banco.AbrirSessao(conta);
        var novaTentativa = await outraSessao.Porta<IRegistroDeIdempotencia>()
            .ReservarAsync(chave, Rota, "outro-hash", CancellationToken.None);
        novaTentativa.Sucesso.ShouldBeTrue();
        novaTentativa.Valor.RespostaGuardada.ShouldBeNull();
    }

    [Fact]
    public async Task Requisicao_que_cai_no_meio_nao_deixa_a_chave_presa()
    {
        var conta = Dados.NovaConta();
        var chave = Guid.NewGuid();

        // A sessão é encerrada sem guardar a resposta nem liberar, como num processo que caiu.
        await using (var sessao = banco.AbrirSessao(conta))
        {
            await sessao.Porta<IRegistroDeIdempotencia>().ReservarAsync(chave, Rota, Hash, CancellationToken.None);
            await CadastrarClienteAsync(sessao, conta);
        }

        (await LinhasConfirmadasAsync(conta)).ShouldBe((Chaves: 0, Clientes: 0));

        await using var outraSessao = banco.AbrirSessao(conta);
        var novaTentativa = await outraSessao.Porta<IRegistroDeIdempotencia>()
            .ReservarAsync(chave, Rota, Hash, CancellationToken.None);
        novaTentativa.Sucesso.ShouldBeTrue();
        novaTentativa.Valor.RespostaGuardada.ShouldBeNull();
    }

    [Fact]
    public async Task Segunda_reserva_da_mesma_chave_enquanto_a_primeira_nao_termina_e_recusada_sem_esperar()
    {
        var conta = Dados.NovaConta();
        var chave = Guid.NewGuid();
        await using var primeira = banco.AbrirSessao(conta);
        await using var segunda = banco.AbrirSessao(conta);
        await primeira.Porta<IRegistroDeIdempotencia>().ReservarAsync(chave, Rota, Hash, CancellationToken.None);

        var paralela = await segunda.Porta<IRegistroDeIdempotencia>().ReservarAsync(chave, Rota, Hash, CancellationToken.None);

        paralela.Erro.ShouldBe(ErrosDeIdempotencia.EmAndamento);
    }

    [Fact]
    public async Task Reserva_sem_conta_na_sessao_e_sessao_invalida()
    {
        await using var sessao = banco.AbrirSessao(conta: null);

        var reserva = await sessao.Porta<IRegistroDeIdempotencia>()
            .ReservarAsync(Guid.NewGuid(), Rota, Hash, CancellationToken.None);

        reserva.Erro.ShouldBe(ErrosDeSessao.Invalida);
    }

    // Contar ao gravar contaria duas vezes o pedido da requisição que caiu antes do commit e foi refeita
    // com a mesma chave. O que espera a confirmação roda uma vez, e só na tentativa que vale.
    [Fact]
    public async Task O_que_espera_a_confirmacao_so_roda_quando_a_resposta_e_guardada()
    {
        var conta = Dados.NovaConta();
        var chave = Guid.NewGuid();
        var confirmacoes = 0;

        // A primeira tentativa cai depois de gravar, sem guardar a resposta nem liberar.
        await using (var queCaiu = banco.AbrirSessao(conta))
        {
            await queCaiu.Porta<IRegistroDeIdempotencia>().ReservarAsync(chave, Rota, Hash, CancellationToken.None);
            await CadastrarClienteAsync(queCaiu, conta, () => confirmacoes++);
        }

        // A segunda termina em erro e libera a chave.
        await using (var liberada = banco.AbrirSessao(conta))
        {
            var registro = liberada.Porta<IRegistroDeIdempotencia>();
            await registro.ReservarAsync(chave, Rota, Hash, CancellationToken.None);
            await CadastrarClienteAsync(liberada, conta, () => confirmacoes++);
            await registro.LiberarAsync(CancellationToken.None);
        }

        confirmacoes.ShouldBe(0);

        await using var reenvio = banco.AbrirSessao(conta);
        var doReenvio = reenvio.Porta<IRegistroDeIdempotencia>();
        await doReenvio.ReservarAsync(chave, Rota, Hash, CancellationToken.None);
        await CadastrarClienteAsync(reenvio, conta, () => confirmacoes++);
        confirmacoes.ShouldBe(0);

        await doReenvio.GuardarRespostaAsync(Resposta, CancellationToken.None);

        confirmacoes.ShouldBe(1);
        (await LinhasConfirmadasAsync(conta)).ShouldBe((Chaves: 1, Clientes: 1));
    }

    [Fact]
    public async Task Sem_chave_reservada_o_que_espera_a_confirmacao_roda_ao_gravar()
    {
        var conta = Dados.NovaConta();
        var confirmacoes = 0;
        await using var sessao = banco.AbrirSessao(conta);

        await CadastrarClienteAsync(sessao, conta, () => confirmacoes++);

        confirmacoes.ShouldBe(1);
        (await LinhasConfirmadasAsync(conta)).ShouldBe((Chaves: 0, Clientes: 1));
    }

    private static async Task CadastrarClienteAsync(SessaoDeBanco sessao, ContaId conta, Action? depoisDeConfirmar = null)
    {
        var unidadeDeTrabalho = sessao.Porta<IUnidadeDeTrabalho>();
        sessao.Porta<IClienteRepository>().Adicionar(Dados.Cliente(conta));

        if (depoisDeConfirmar is not null)
        {
            unidadeDeTrabalho.DepoisDeConfirmar(depoisDeConfirmar);
        }

        await unidadeDeTrabalho.SalvarAsync(CancellationToken.None);
    }

    private async Task<(int Chaves, int Clientes)> LinhasConfirmadasAsync(ContaId conta)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);

        var chaves = await conexao.UmAsync<int>(
            "select count(*)::int from plataforma.chaves_idempotencia where conta_id = @conta",
            ("conta", conta.Valor));
        var clientes = await conexao.UmAsync<int>(
            "select count(*)::int from clientes.clientes where conta_id = @conta",
            ("conta", conta.Valor));

        return (chaves, clientes);
    }
}
