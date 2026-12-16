using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Pedidos.Application.Pedidos.Integracao;
using Pedidos.Domain.Comum;
using Pedidos.Infrastructure.Persistencia.Plataforma;

namespace Pedidos.Infrastructure.Persistencia.Interceptors;

/// <summary>
/// Antes de gravar, transforma os eventos de domínio dos agregados em mensagens do outbox. Elas
/// entram na mesma gravação, logo na mesma transação: não existe alteração sem mensagem, nem
/// mensagem de alteração que não aconteceu.
/// </summary>
public sealed class EventosNoOutboxInterceptor(TimeProvider relogio) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        MoverEventosParaOOutbox(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        MoverEventosParaOOutbox(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void MoverEventosParaOOutbox(DbContext? contexto)
    {
        if (contexto is null)
        {
            return;
        }

        var agora = relogio.GetUtcNow();
        var traceparent = Activity.Current?.Id;

        // Recolhe de qualquer agregado rastreado. Evento sem mensagem definida faz o conversor falhar
        // alto: nenhum evento some em silêncio.
        var agregados = contexto.ChangeTracker.Entries<IAgregadoComEventos>()
            .Select(entrada => entrada.Entity)
            .ToList();

        foreach (var agregado in agregados)
        {
            foreach (var evento in agregado.Eventos)
            {
                contexto.Add(MensagemDoOutbox.De(ConversorDeEventosDePedido.Converter(evento), traceparent, agora));
            }

            // Os eventos já viraram linhas rastreadas: limpar aqui evita mensagem em dobro se a gravação for repetida.
            agregado.LimparEventos();
        }
    }
}
