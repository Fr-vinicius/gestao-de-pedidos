using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Identidade.Sair;

/// <summary>Encerra a sessão: revoga a família inteira do refresh token apresentado.</summary>
public sealed class SairHandler(
    IUsuarioAtual usuarioAtual,
    IRefreshTokenRepository refreshTokens,
    IEmissorDeTokens emissor,
    IUnidadeDeTrabalho unidadeDeTrabalho,
    TimeProvider relogio)
{
    public async Task<Resultado> ExecutarAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (usuarioAtual.UsuarioId is not { } usuario)
        {
            return Resultado.Falha(ErrosDeSessao.Invalida);
        }

        // Sair sem refresh token, ou com um que não existe, já é estar fora: não há o que revogar.
        if (string.IsNullOrEmpty(refreshToken))
        {
            return Resultado.Ok();
        }

        var hash = emissor.HashDoRefreshToken(refreshToken);

        var familia = await refreshTokens.ObterFamiliaAsync(hash, cancellationToken);
        if (familia is null)
        {
            return Resultado.Ok();
        }

        // Na mesma fila da renovação: um sucessor emitido no mesmo instante não escapa da revogação.
        await refreshTokens.TravarSessaoAsync(familia.Value, cancellationToken);

        var apresentado = await refreshTokens.ObterPorHashAsync(hash, cancellationToken);

        // Ninguém encerra a sessão de outro usuário apresentando o token dele.
        if (apresentado is null || apresentado.UsuarioId != usuario)
        {
            return Resultado.Ok();
        }

        var agora = relogio.GetUtcNow();
        foreach (var token in await refreshTokens.ListarDaFamiliaAsync(apresentado.FamiliaId, cancellationToken))
        {
            token.Revogar(agora);
        }

        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        return Resultado.Ok();
    }
}
