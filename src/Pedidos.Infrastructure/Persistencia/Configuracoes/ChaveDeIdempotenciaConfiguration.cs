using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pedidos.Infrastructure.Persistencia.Plataforma;

namespace Pedidos.Infrastructure.Persistencia.Configuracoes;

internal sealed class ChaveDeIdempotenciaConfiguration : IEntityTypeConfiguration<ChaveDeIdempotencia>
{
    // SHA-256 em hexadecimal.
    private const int TamanhoDoHash = 64;

    public void Configure(EntityTypeBuilder<ChaveDeIdempotencia> builder)
    {
        builder.ToTable("chaves_idempotencia", Esquemas.Plataforma);

        builder.HasKey(chave => new { chave.ContaId, chave.Chave });
        builder.Property(chave => chave.ContaId);
        builder.Property(chave => chave.Chave);
        builder.Property(chave => chave.Rota).HasMaxLength(100);
        builder.Property(chave => chave.HashRequisicao).HasMaxLength(TamanhoDoHash);
        builder.Property(chave => chave.Situacao).HasConversion<string>().HasMaxLength(20);
        builder.Property(chave => chave.StatusHttp);
        builder.Property(chave => chave.Resposta);
        builder.Property(chave => chave.CriadaEm);
        builder.Property(chave => chave.ExpiraEm);
    }
}
