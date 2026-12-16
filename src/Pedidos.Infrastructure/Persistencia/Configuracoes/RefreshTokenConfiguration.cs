using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pedidos.Domain.Identidade;

namespace Pedidos.Infrastructure.Persistencia.Configuracoes;

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens", Esquemas.Identidade);

        builder.HasKey(token => token.Id);
        builder.Property(token => token.Id).ValueGeneratedNever();
        builder.Property(token => token.UsuarioId);
        builder.Property(token => token.FamiliaId);
        builder.Property(token => token.TokenHash);
        builder.Property(token => token.ExpiraEm);
        builder.Property(token => token.UsadoEm);
        builder.Property(token => token.RevogadoEm);
        builder.Property(token => token.CriadoEm);

        builder.HasIndex(token => token.TokenHash).IsUnique();
        builder.HasIndex(token => token.FamiliaId);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(token => token.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
