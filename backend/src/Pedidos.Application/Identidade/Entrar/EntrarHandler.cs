using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Identidade.Entrar;

/// <summary>
/// Confere e-mail e senha e abre a sessão. Conta as senhas erradas, e o usuário decide o bloqueio.
/// Toda recusa é a mesma: nem o texto nem o tempo de resposta dizem se o e-mail tem cadastro.
/// </summary>
public sealed class EntrarHandler(
    IUsuarioRepository usuarios,
    IHashDeSenha hashDeSenha,
    AberturaDeSessao aberturaDeSessao,
    IUnidadeDeTrabalho unidadeDeTrabalho,
    TimeProvider relogio)
{
    public async Task<Resultado<Sessao>> ExecutarAsync(EntrarComando comando, CancellationToken cancellationToken)
    {
        var agora = relogio.GetUtcNow();
        var senha = comando.Senha ?? string.Empty;

        var email = Email.Criar(comando.Email);
        Usuario? usuario = null;
        if (email.Sucesso)
        {
            // Tentativas simultâneas no mesmo e-mail entram em fila. Sem isso todas leriam a mesma
            // contagem, e quem dispara em paralelo testaria muito mais de cinco senhas antes do bloqueio.
            await usuarios.TravarEmailAsync(email.Valor, cancellationToken);
            usuario = await usuarios.ObterPorEmailAsync(email.Valor, cancellationToken);
        }

        if (usuario is null)
        {
            // Sem usuário não há o que conferir, mas a conferência roda assim mesmo: sem ela, a resposta
            // mais rápida denunciaria que o e-mail não tem cadastro.
            hashDeSenha.Confere(hashDeSenha.HashFalso, senha);
            return ErrosDeUsuario.CredenciaisInvalidas;
        }

        // A senha é conferida também durante o bloqueio, pelo mesmo motivo: bloqueio só existe para
        // e-mail cadastrado, e uma recusa mais rápida ou com outro texto o denunciaria.
        var senhaConfere = hashDeSenha.Confere(usuario.SenhaHash, senha);

        if (usuario.EstaBloqueado(agora))
        {
            return ErrosDeUsuario.CredenciaisInvalidas;
        }

        if (!senhaConfere)
        {
            usuario.RegistrarTentativaFalha(agora);
            await unidadeDeTrabalho.SalvarAsync(cancellationToken);

            return ErrosDeUsuario.CredenciaisInvalidas;
        }

        usuario.RegistrarLoginBemSucedido();
        var sessao = aberturaDeSessao.Abrir(usuario, agora);

        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        return Resultado.Ok(sessao);
    }
}
