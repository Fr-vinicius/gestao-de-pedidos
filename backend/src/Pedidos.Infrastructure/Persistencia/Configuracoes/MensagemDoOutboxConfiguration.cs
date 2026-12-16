using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pedidos.Infrastructure.Persistencia.Plataforma;

namespace Pedidos.Infrastructure.Persistencia.Configuracoes;

internal sealed class MensagemDoOutboxConfiguration : IEntityTypeConfiguration<MensagemDoOutbox>
{
    // Formato W3C: versão, trace id, span id e flags.
    private const int TamanhoDoTraceparent = 55;

    public void Configure(EntityTypeBuilder<MensagemDoOutbox> builder)
    {
        builder.ToTable("outbox_mensagens", Esquemas.Plataforma);

        builder.HasKey(mensagem => mensagem.Id);
        builder.Property(mensagem => mensagem.Id).ValueGeneratedNever();
        builder.Property(mensagem => mensagem.ContaId);
        builder.Property(mensagem => mensagem.Tipo).HasMaxLength(100);
        builder.Property(mensagem => mensagem.Versao);
        builder.Property(mensagem => mensagem.Payload).HasColumnType("jsonb");
        builder.Property(mensagem => mensagem.CorrelationId);
        builder.Property(mensagem => mensagem.Traceparent).HasMaxLength(TamanhoDoTraceparent);
        builder.Property(mensagem => mensagem.CriadaEm);
        builder.Property(mensagem => mensagem.EnviadaEm);
        builder.Property(mensagem => mensagem.Tentativas);
        builder.Property(mensagem => mensagem.UltimoErro);

        // Parcial: o publicador só procura o que ainda não saiu, e as enviadas não pesam no índice.
        builder.HasIndex(mensagem => mensagem.CriadaEm)
            .HasFilter("enviada_em IS NULL")
            .HasDatabaseName("ix_outbox_mensagens_pendentes");
    }
}
