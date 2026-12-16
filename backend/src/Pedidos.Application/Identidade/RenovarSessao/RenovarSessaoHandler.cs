using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Identidade.RenovarSessao;

/// <summary>
/// Troca o refresh token por um novo, da mesma família, e emite outro access token. Cada token vale
/// para um uso só.
/// </summary>
public sealed class RenovarSessaoHandler(
    IRefreshTokenRepository refreshTokens,
    IUsuarioRepository usuarios,
    IEmissorDeTokens emissor,
    IGeradorDeId ids,
    IUnidadeDeTrabalho unidadeDeTrabalho,
    TimeProvider relogio)
{
    public async Task<Resultado<Sessao>> ExecutarAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return ErrosDeRefreshToken.Inativo;
        }

        var agora = relogio.GetUtcNow();
        var hash = emissor.HashDoRefreshToken(refreshToken);

        var familia = await refreshTokens.ObterFamiliaAsync(hash, cancellationToken);
        if (familia is null)
        {
            return ErrosDeRefreshToken.Inativo;
        }

        // Tudo o que mexe na mesma sessão entra em fila. Sem isso, duas renovações simultâneas do mesmo
        // token passariam as duas, e a cópia roubada ganharia um sucessor válido sem ninguém notar.
        await refreshTokens.TravarSessaoAsync(familia.Value, cancellationToken);

        var atual = await refreshTokens.ObterPorHashAsync(hash, cancellationToken);
        if (atual is null)
        {
            return ErrosDeRefreshToken.Inativo;
        }

        if (atual.JaFoiUsado)
        {
            // Token usado que reaparece é cópia: alguém além do dono o tem. Não dá para saber quem é
            // quem, então a sessão inteira cai, inclusive o sucessor que estiver valendo.
            foreach (var token in await refreshTokens.ListarDaFamiliaAsync(atual.FamiliaId, cancellationToken))
            {
                token.Revogar(agora);
            }

            await unidadeDeTrabalho.SalvarAsync(cancellationToken);
            return ErrosDeRefreshToken.Inativo;
        }

        var gerado = emissor.GerarRefreshToken();
        var sucessor = atual.Renovar(ids.Novo(), gerado.Hash, agora);
        if (sucessor.Falhou)
        {
            return sucessor.Erro;
        }

        var usuario = await usuarios.ObterPorIdAsync(atual.UsuarioId, cancellationToken);
        if (usuario is null)
        {
            return ErrosDeRefreshToken.Inativo;
        }

        refreshTokens.Adicionar(sucessor.Valor);
        var accessToken = emissor.EmitirAccessToken(usuario, agora);

        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        return Resultado.Ok(new Sessao(accessToken.Valor, accessToken.ExpiraEm, gerado.Valor, sucessor.Valor.ExpiraEm));
    }
}
