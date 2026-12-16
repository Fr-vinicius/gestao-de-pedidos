using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pedidos.Domain.Catalogo;

namespace Pedidos.Infrastructure.Persistencia.Configuracoes;

internal sealed class ProdutoConfiguration : IEntityTypeConfiguration<Produto>
{
    public void Configure(EntityTypeBuilder<Produto> builder)
    {
        builder.ToTable("produtos", Esquemas.Catalogo);

        builder.HasKey(produto => produto.Id);
        // Alvo da chave estrangeira composta do pedido: é o que impede um pedido de apontar para o produto de outra conta.
        builder.HasAlternateKey(produto => new { produto.ContaId, produto.Id });

        builder.Property(produto => produto.Id).ValueGeneratedNever();
        builder.Property(produto => produto.ContaId);
        builder.Property(produto => produto.Nome);
        builder.Property(produto => produto.Preco);
        builder.Property(produto => produto.CriadoEm);
    }
}
