using Microsoft.Extensions.Time.Testing;
using Pedidos.Application.Identidade;
using Pedidos.Application.Identidade.Entrar;
using Pedidos.Application.Identidade.ObterSessaoAtual;
using Pedidos.Application.Identidade.RegistrarConta;
using Pedidos.Application.Identidade.RenovarSessao;
using Pedidos.Application.Identidade.Sair;
using Pedidos.Application.Tests.Suporte;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;
using Shouldly;

namespace Pedidos.Application.Tests.Identidade.Suporte;

/// <summary>Os casos de uso de identidade ligados a portas em memória e a um relógio que o teste controla.</summary>
internal sealed class AmbienteDeIdentidade
{
    public const string Email = "maria@exemplo.com";
    public const string Senha = "senha-de-teste-1";

    public static readonly DateTimeOffset Agora = new(2026, 12, 17, 14, 32, 5, TimeSpan.Zero);

    public FakeTimeProvider Relogio { get; } = new(Agora);

    public ContasEmMemoria Contas { get; } = new();

    public UsuariosEmMemoria Usuarios { get; } = new();

    public RefreshTokensEmMemoria RefreshTokens { get; } = new();

    public HashDeSenhaFalso HashDeSenha { get; } = new();

    public EmissorDeTokensFalso Emissor { get; } = new();

    public GeradorDeIdSequencial Ids { get; } = new();

    public UnidadeDeTrabalhoFalsa UnidadeDeTrabalho { get; } = new();

    public SessaoFalsa Requisicao { get; } = new();

    public RegistrarContaHandler Registrar =>
        new(Contas, Usuarios, HashDeSenha, Abertura, Ids, UnidadeDeTrabalho, Relogio);

    public EntrarHandler Entrar => new(Usuarios, HashDeSenha, Abertura, UnidadeDeTrabalho, Relogio);

    public RenovarSessaoHandler Renovar => new(RefreshTokens, Usuarios, Emissor, Ids, UnidadeDeTrabalho, Relogio);

    public SairHandler Sair => new(Requisicao, RefreshTokens, Emissor, UnidadeDeTrabalho, Relogio);

    public ObterSessaoAtualHandler ObterSessaoAtual =>
        new(Requisicao, Requisicao, new ConsultaDeSessaoAtualEmMemoria(Usuarios, Contas));

    private AberturaDeSessao Abertura => new(Emissor, RefreshTokens, Ids);

    /// <summary>Cadastra a Maria e devolve a sessão aberta no cadastro. Zera a contagem de gravações e as travas pedidas.</summary>
    public async Task<(Usuario Usuario, Sessao Sessao)> ComMariaCadastradaAsync(string email = Email)
    {
        var comando = new RegistrarContaComando("Loja da Maria", "Maria Souza", email, Senha);
        var resultado = await Registrar.ExecutarAsync(comando, CancellationToken.None);

        resultado.Erro.ShouldBeNull();
        UnidadeDeTrabalho.Zerar();
        Usuarios.EmailsTravados.Clear();

        return (Usuarios.Itens[^1], resultado.Valor);
    }

    /// <summary>Põe o usuário na requisição, como a API faz ao validar o access token.</summary>
    public void Autenticar(Usuario usuario)
    {
        Requisicao.UsuarioId = usuario.Id;
        Requisicao.ContaId = usuario.ContaId;
    }

    public Task<Resultado<Sessao>> EntrarComAsync(string? email, string? senha) =>
        Entrar.ExecutarAsync(new EntrarComando(email, senha), CancellationToken.None);
}
