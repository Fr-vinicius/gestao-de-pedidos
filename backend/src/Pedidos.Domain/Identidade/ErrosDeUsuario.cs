using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Identidade;

public static class ErrosDeUsuario
{
    public static readonly ErroDeDominio SenhaSemHash =
        ErroDeDominio.Validacao("usuario.senha_sem_hash", "Usuário precisa de uma senha com hash.");

    public static readonly ErroDeDominio EmailJaCadastrado =
        ErroDeDominio.Conflito("usuario.email_ja_cadastrado", "E-mail já cadastrado. Entrar com este e-mail ou usar outro.");

    // A mesma resposta para e-mail que não existe, senha errada e usuário bloqueado: quem tenta não descobre
    // qual dos três foi, nem se o e-mail tem cadastro. O aviso do bloqueio vai sempre, para o dono da conta saber da regra.
    public static readonly ErroDeDominio CredenciaisInvalidas = ErroDeDominio.NaoAutorizado(
        "usuario.credenciais_invalidas",
        $"E-mail ou senha incorretos. Após {Usuario.MaximoDeTentativas} tentativas erradas, o acesso fica bloqueado por {(int)Usuario.DuracaoDoBloqueio.TotalMinutes} minutos.");
}
