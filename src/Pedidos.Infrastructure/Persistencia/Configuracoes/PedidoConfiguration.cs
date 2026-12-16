using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Infrastructure.Persistencia.Configuracoes;

internal sealed class PedidoConfiguration : IEntityTypeConfiguration<Pedido>
{
    // Sai do próprio enum, para o CHECK do banco nunca aceitar um status que o domínio não conhece.
    private static readonly string StatusPermitidos =
        string.Join(", ", Enum.GetNames<StatusDoPedido>().Select(status => $"'{status}'"));

    public void Configure(EntityTypeBuilder<Pedido> builder)
    {
        builder.ToTable("pedidos", Esquemas.Pedidos, tabela =>
        {
            tabela.HasCheckConstraint("ck_pedidos_status", $"status in ({StatusPermitidos})");
            tabela.HasCheckConstraint("ck_pedidos_valor_positivo", "valor > 0");
        });

        builder.HasKey(pedido => pedido.Id);
        // Alvo da chave estrangeira composta do histórico.
        builder.HasAlternateKey(pedido => new { pedido.ContaId, pedido.Id });

        builder.Property(pedido => pedido.Id).ValueGeneratedNever();
        builder.Property(pedido => pedido.ContaId);
        builder.Property(pedido => pedido.Valor);
        builder.Property(pedido => pedido.Status);
        builder.Property(pedido => pedido.DataCriacao);
        builder.Property(pedido => pedido.AtualizadoEm);

        // O retrato do cliente e do produto no momento da venda mora na própria linha do pedido.
        builder.ComplexProperty(pedido => pedido.Cliente, cliente =>
        {
            cliente.Property(retrato => retrato.Id).HasColumnName("cliente_id");
            cliente.Property(retrato => retrato.Nome).HasColumnName("cliente_nome");
        });
        builder.ComplexProperty(pedido => pedido.Produto, produto =>
        {
            produto.Property(retrato => retrato.Id).HasColumnName("produto_id");
            produto.Property(retrato => retrato.Nome).HasColumnName("produto_nome");
            produto.Property(retrato => retrato.PrecoDeCadastro).HasColumnName("produto_preco");
        });

        // Token de concorrência: o xmin muda a cada gravação da linha, e a segunda de duas escritas simultâneas falha.
        builder.Property<uint>("xmin").IsRowVersion();

        builder.HasIndex(pedido => new { pedido.ContaId, pedido.DataCriacao }).IsDescending(false, true);
        builder.HasIndex(pedido => new { pedido.ContaId, pedido.Status });

        // O banco devolve as linhas em qualquer ordem. A sequência é garantida por Pedido.Historico.
        builder.OwnsMany(pedido => pedido.Historico, ConfigurarHistorico);
        builder.Navigation(pedido => pedido.Historico).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static void ConfigurarHistorico(OwnedNavigationBuilder<Pedido, AlteracaoDeStatus> historico)
    {
        const string Id = "Id";
        const string PedidoId = "PedidoId";

        historico.ToTable("historico_status_pedido", Esquemas.Pedidos);

        // O id e a conta são colunas da tabela, e não do domínio: a linha do histórico só existe dentro do pedido.
        // O id é um UUID v7 gerado na aplicação pelo provedor, e a conta é preenchida na gravação.
        historico.Property<Guid>(Id);
        historico.HasKey(Id);
        historico.Property<ContaId>(nameof(Pedido.ContaId));
        historico.WithOwner().HasForeignKey(PedidoId);

        historico.Property(alteracao => alteracao.StatusAnterior);
        historico.Property(alteracao => alteracao.StatusNovo);
        historico.Property(alteracao => alteracao.OcorridoEm);

        // Trava do banco contra transição duplicada, além da regra do agregado.
        historico.HasIndex(PedidoId, nameof(AlteracaoDeStatus.StatusNovo)).IsUnique();
    }
}
