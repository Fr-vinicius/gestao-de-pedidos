using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pedidos.Infrastructure.Persistencia.Plataforma;

namespace Pedidos.Infrastructure.Persistencia.Configuracoes;

internal sealed class MensagemProcessadaConfiguration : IEntityTypeConfiguration<MensagemProcessada>
{
    public void Configure(EntityTypeBuilder<MensagemProcessada> builder)
    {
        builder.ToTable("mensagens_processadas", Esquemas.Plataforma);

        builder.HasKey(mensagem => new { mensagem.Consumidor, mensagem.MessageId });
        builder.Property(mensagem => mensagem.Consumidor).HasMaxLength(100);
        builder.Property(mensagem => mensagem.MessageId);
        builder.Property(mensagem => mensagem.ProcessadaEm);
    }
}
