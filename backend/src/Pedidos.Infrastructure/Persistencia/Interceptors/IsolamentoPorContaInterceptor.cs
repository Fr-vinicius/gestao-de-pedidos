using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;

namespace Pedidos.Infrastructure.Persistencia.Interceptors;

/// <summary>
/// Camada de aplicação do isolamento entre contas, na gravação: preenche a conta nas linhas que não a
/// têm no domínio (histórico do pedido) e recusa gravar qualquer coisa que pertença a outra conta.
/// Toda entidade com ContaId entra na conferência, para tabela nova já nascer protegida.
/// </summary>
public sealed class IsolamentoPorContaInterceptor(IContaAtual contaAtual) : SaveChangesInterceptor
{
    private const string PropriedadeDaConta = nameof(ContaId);

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ConferirConta(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ConferirConta(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ConferirConta(DbContext? contexto)
    {
        if (contexto is null)
        {
            return;
        }

        var conta = contaAtual.ContaId;

        foreach (var entrada in contexto.ChangeTracker.Entries().Where(PertenceAUmaConta))
        {
            var propriedade = entrada.Property(PropriedadeDaConta);

            if (conta is not null && entrada.State == EntityState.Added && propriedade.Metadata.IsShadowProperty())
            {
                propriedade.CurrentValue = conta;
            }

            if (conta is null || !conta.Equals(propriedade.CurrentValue))
            {
                // Defeito de programação ou tentativa de atravessar contas: não é falha esperada, então sobe como exceção.
                throw new InvalidOperationException(
                    $"Gravação recusada: {entrada.Metadata.ShortName()} não pertence à conta da sessão.");
            }
        }
    }

    private static bool PertenceAUmaConta(EntityEntry entrada) =>
        entrada.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
        // O usuário fica de fora: cadastro e login gravam antes de existir sessão, e a identidade não tem RLS.
        && entrada.Entity is not Usuario
        && entrada.Metadata.FindProperty(PropriedadeDaConta) is not null;
}
