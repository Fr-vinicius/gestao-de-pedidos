using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;

namespace Pedidos.Infrastructure.Persistencia.Configuracoes;

internal sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuarios", Esquemas.Identidade);

        builder.HasKey(usuario => usuario.Id);
        builder.Property(usuario => usuario.Id).ValueGeneratedNever();
        builder.Property(usuario => usuario.ContaId);
        builder.Property(usuario => usuario.Nome).HasMaxLength(TextoDeNome.TamanhoMaximo);
        builder.Property(usuario => usuario.Email);
        builder.Property(usuario => usuario.SenhaHash);
        builder.Property(usuario => usuario.TentativasFalhas);
        builder.Property(usuario => usuario.BloqueadoAte);
        builder.Property(usuario => usuario.CriadoEm);

        builder.HasIndex(usuario => usuario.Email).IsUnique();

        builder.HasOne<Conta>()
            .WithMany()
            .HasForeignKey(usuario => usuario.ContaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
