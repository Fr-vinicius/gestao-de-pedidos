using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Plataforma;

/// <summary>
/// A chave, o que o caso de uso grava e a resposta guardada ficam em uma transação só: ou tudo é
/// confirmado, ou nada é. A requisição paralela com a mesma chave é reconhecida por uma trava
/// consultiva tentada sem esperar, e não por uma linha já confirmada: se o processo cair no meio, o
/// banco desfaz a transação e solta a trava, e a chave não fica presa.
/// </summary>
internal sealed class RegistroDeIdempotencia(
    PedidosDbContext contexto,
    TransacaoAtual transacao,
    TravaPorChave trava,
    IContaAtual contaAtual,
    TimeProvider relogio)
    : IRegistroDeIdempotencia
{
    private ChaveDeIdempotencia? _reservada;

    public async Task<Resultado<ReservaDeChave>> ReservarAsync(
        Guid chave,
        string rota,
        string hashDaRequisicao,
        CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is not { } conta)
        {
            return ErrosDeSessao.Invalida;
        }

        await transacao.ReservarAsync(cancellationToken);

        // A chave vale por conta: a mesma chave em duas contas não disputa a trava nem a linha.
        if (!await trava.TentarAsync($"idempotencia:{conta.Valor:N}:{chave:N}", cancellationToken))
        {
            return await DesistirAsync(ErrosDeIdempotencia.EmAndamento, cancellationToken);
        }

        var agora = relogio.GetUtcNow();
        var existente = await contexto.ChavesDeIdempotencia
            .AsNoTracking()
            .FirstOrDefaultAsync(linha => linha.ContaId == conta && linha.Chave == chave, cancellationToken);

        if (existente is not null && !existente.Venceu(agora))
        {
            return await ResponderPelaExistenteAsync(existente, rota, hashDaRequisicao, cancellationToken);
        }

        if (existente is not null)
        {
            // Chave vencida é chave nova: a linha antiga sai para a nova entrar no lugar.
            await contexto.ChavesDeIdempotencia
                .Where(linha => linha.ContaId == conta && linha.Chave == chave)
                .ExecuteDeleteAsync(cancellationToken);
        }

        _reservada = ChaveDeIdempotencia.Reservar(conta, chave, rota, hashDaRequisicao, agora);
        contexto.ChavesDeIdempotencia.Add(_reservada);
        await contexto.SaveChangesAsync(cancellationToken);

        return Resultado.Ok(ReservaDeChave.Nova);
    }

    public async Task GuardarRespostaAsync(RespostaGuardada resposta, CancellationToken cancellationToken)
    {
        var reservada = _reservada
            ?? throw new InvalidOperationException("Não há chave reservada nesta requisição para guardar a resposta.");

        reservada.Concluir(resposta.Status, RespostaEmTexto.Escrever(resposta));
        await contexto.SaveChangesAsync(cancellationToken);
        await transacao.ConfirmarAsync(cancellationToken);
    }

    public Task LiberarAsync(CancellationToken cancellationToken) => transacao.DesfazerAsync(cancellationToken);

    private async Task<Resultado<ReservaDeChave>> ResponderPelaExistenteAsync(
        ChaveDeIdempotencia existente,
        string rota,
        string hashDaRequisicao,
        CancellationToken cancellationToken)
    {
        if (!existente.EDaRequisicao(rota, hashDaRequisicao))
        {
            return await DesistirAsync(ErrosDeIdempotencia.ChaveReutilizada, cancellationToken);
        }

        // Linha sem resposta só existe dentro da transação de quem a reservou. Se aparecer confirmada,
        // a requisição dona dela não terminou.
        if (existente is not { StatusHttp: { } status, Resposta: { } resposta })
        {
            return await DesistirAsync(ErrosDeIdempotencia.EmAndamento, cancellationToken);
        }

        await transacao.DesfazerAsync(cancellationToken);

        return Resultado.Ok(new ReservaDeChave(RespostaEmTexto.Ler(status, resposta)));
    }

    // Nada foi gravado: a transação termina aqui, para a trava não ficar presa até o fim da requisição.
    private async Task<Resultado<ReservaDeChave>> DesistirAsync(ErroDeDominio erro, CancellationToken cancellationToken)
    {
        await transacao.DesfazerAsync(cancellationToken);
        return erro;
    }
}
