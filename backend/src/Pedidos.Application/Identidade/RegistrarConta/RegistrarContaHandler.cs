using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Identidade.RegistrarConta;

/// <summary>Cria a conta e o primeiro usuário dela, e já abre a sessão.</summary>
public sealed class RegistrarContaHandler(
    IContaRepository contas,
    IUsuarioRepository usuarios,
    IHashDeSenha hashDeSenha,
    AberturaDeSessao aberturaDeSessao,
    IGeradorDeId ids,
    IUnidadeDeTrabalho unidadeDeTrabalho,
    TimeProvider relogio)
{
    public async Task<Resultado<Sessao>> ExecutarAsync(RegistrarContaComando comando, CancellationToken cancellationToken)
    {
        var agora = relogio.GetUtcNow();

        var email = Email.Criar(comando.Email);
        if (email.Falhou)
        {
            return email.Erro;
        }

        var senha = Senha.Criar(comando.Senha);
        if (senha.Falhou)
        {
            return senha.Erro;
        }

        var conta = Conta.Criar(new ContaId(ids.Novo()), comando.NomeDaConta, agora);
        if (conta.Falhou)
        {
            return conta.Erro;
        }

        // Dois cadastros simultâneos do mesmo e-mail entram em fila: o segundo já encontra o primeiro gravado
        // e recebe o conflito, em vez de esbarrar no índice único do banco.
        await usuarios.TravarEmailAsync(email.Valor, cancellationToken);

        // O e-mail é único no sistema inteiro, e não por conta: é por ele que o login acha o usuário.
        if (await usuarios.ExisteComEmailAsync(email.Valor, cancellationToken))
        {
            return ErrosDeUsuario.EmailJaCadastrado;
        }

        var usuario = Usuario.Criar(
            new UsuarioId(ids.Novo()),
            conta.Valor.Id,
            comando.Nome,
            email.Valor,
            hashDeSenha.Gerar(senha.Valor),
            agora);
        if (usuario.Falhou)
        {
            return usuario.Erro;
        }

        contas.Adicionar(conta.Valor);
        usuarios.Adicionar(usuario.Valor);
        var sessao = aberturaDeSessao.Abrir(usuario.Valor, agora);

        await unidadeDeTrabalho.SalvarAsync(cancellationToken);

        return Resultado.Ok(sessao);
    }
}
