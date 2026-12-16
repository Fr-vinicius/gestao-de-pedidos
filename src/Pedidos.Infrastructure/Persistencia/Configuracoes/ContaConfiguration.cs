using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;

namespace Pedidos.Infrastructure.Persistencia.Configuracoes;

internal sealed class ContaConfiguration : IEntityTypeConfiguration<Conta>
{
    public void Configure(EntityTypeBuilder<Conta> builder)
    {
        builder.ToTable("contas", Esquemas.Identidade);

        builder.HasKey(conta => conta.Id);
        builder.Property(conta => conta.Id).ValueGeneratedNever();
        builder.Property(conta => conta.Nome).HasMaxLength(TextoDeNome.TamanhoMaximo);
        builder.Property(conta => conta.CriadaEm);
    }
}
