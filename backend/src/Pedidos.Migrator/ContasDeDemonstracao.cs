using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;
using Pedidos.Infrastructure.Identidade;
using Pedidos.Infrastructure.Persistencia;

namespace Pedidos.Migrator;

/// <summary>
/// Seed opcional: duas contas, com um usuário cada, para testar o isolamento entrando nas duas.
/// Roda a cada subida, então conta que já existe é deixada como está.
/// </summary>
public static class ContasDeDemonstracao
{
    public const string Secao = "Seed";

    private const int Quantidade = 2;

    /// <summary>Devolve quantas contas foram criadas nesta execução.</summary>
    public static async Task<Resultado<int>> CriarAsync(
        PedidosDbContext contexto,
        IConfiguration configuracao,
        TimeProvider relogio,
        CancellationToken cancellationToken = default)
    {
        var seed = configuracao.GetSection(Secao);
        if (!bool.TryParse(seed["Demo"], out var ligado) || !ligado)
        {
            return Resultado.Ok(0);
        }

        var hashDeSenha = new HashDeSenha();
        var agora = relogio.GetUtcNow();
        var criadas = 0;

        for (var numero = 1; numero <= Quantidade; numero++)
        {
            var enderecoInformado = seed[$"Email{numero}"];
            var senhaInformada = seed[$"Senha{numero}"];
            if (string.IsNullOrWhiteSpace(enderecoInformado) || string.IsNullOrWhiteSpace(senhaInformada))
            {
                continue;
            }

            var email = Email.Criar(enderecoInformado);
            if (email.Falhou)
            {
                return email.Erro;
            }

            var senha = Senha.Criar(senhaInformada);
            if (senha.Falhou)
            {
                return senha.Erro;
            }

            if (await contexto.Usuarios.AnyAsync(existente => existente.Email == email.Valor, cancellationToken))
            {
                continue;
            }

            var conta = Conta.Criar(new ContaId(Guid.CreateVersion7(agora)), $"Conta de demonstração {numero}", agora);
            if (conta.Falhou)
            {
                return conta.Erro;
            }

            var usuario = Usuario.Criar(
                new UsuarioId(Guid.CreateVersion7(agora)),
                conta.Valor.Id,
                $"Demonstração {numero}",
                email.Valor,
                hashDeSenha.Gerar(senha.Valor),
                agora);
            if (usuario.Falhou)
            {
                return usuario.Erro;
            }

            contexto.AddRange(conta.Valor, usuario.Valor);
            criadas++;
        }

        await contexto.SaveChangesAsync(cancellationToken);

        return Resultado.Ok(criadas);
    }
}
