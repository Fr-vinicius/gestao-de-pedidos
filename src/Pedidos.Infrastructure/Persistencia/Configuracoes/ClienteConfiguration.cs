using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pedidos.Domain.Clientes;

namespace Pedidos.Infrastructure.Persistencia.Configuracoes;

internal sealed class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.ToTable("clientes", Esquemas.Clientes);

        builder.HasKey(cliente => cliente.Id);
        // Alvo da chave estrangeira composta do pedido: é o que impede um pedido de apontar para o cliente de outra conta.
        builder.HasAlternateKey(cliente => new { cliente.ContaId, cliente.Id });

        builder.Property(cliente => cliente.Id).ValueGeneratedNever();
        builder.Property(cliente => cliente.ContaId);
        builder.Property(cliente => cliente.Nome);
        builder.Property(cliente => cliente.Email);
        builder.Property(cliente => cliente.CriadoEm);
    }
}
