using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Comum;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;
using Pedidos.Domain.Pedidos;
using Pedidos.Infrastructure.Persistencia.Conversores;
using Pedidos.Infrastructure.Persistencia.Plataforma;

namespace Pedidos.Infrastructure.Persistencia;

public sealed class PedidosDbContext(DbContextOptions<PedidosDbContext> options, IContaAtual contaAtual)
    : DbContext(options)
{
    public DbSet<Conta> Contas => Set<Conta>();

    public DbSet<Usuario> Usuarios => Set<Usuario>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Cliente> Clientes => Set<Cliente>();

    public DbSet<Produto> Produtos => Set<Produto>();

    public DbSet<Pedido> Pedidos => Set<Pedido>();

    public DbSet<MensagemDoOutbox> MensagensDoOutbox => Set<MensagemDoOutbox>();

    public DbSet<MensagemProcessada> MensagensProcessadas => Set<MensagemProcessada>();

    public DbSet<ChaveDeIdempotencia> ChavesDeIdempotencia => Set<ChaveDeIdempotencia>();

    // Os filtros globais apontam para cá. O modelo é montado uma vez e reaproveitado, mas o EF Core lê
    // esta propriedade a cada consulta, na instância que está consultando.
    private ContaId? ContaDaSessao => contaAtual.ContaId;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<ContaId>().HaveConversion<ContaIdConverter>();
        configurationBuilder.Properties<UsuarioId>().HaveConversion<UsuarioIdConverter>();
        configurationBuilder.Properties<ClienteId>().HaveConversion<ClienteIdConverter>();
        configurationBuilder.Properties<ProdutoId>().HaveConversion<ProdutoIdConverter>();
        configurationBuilder.Properties<PedidoId>().HaveConversion<PedidoIdConverter>();

        configurationBuilder.Properties<Dinheiro>().HaveConversion<DinheiroConverter>().HavePrecision(12, 2);
        configurationBuilder.Properties<Email>().HaveConversion<EmailConverter>().HaveMaxLength(Email.TamanhoMaximo);
        configurationBuilder.Properties<NomeDoCliente>()
            .HaveConversion<NomeDoClienteConverter>()
            .HaveMaxLength(TextoDeNome.TamanhoMaximo);
        configurationBuilder.Properties<NomeDoProduto>()
            .HaveConversion<NomeDoProdutoConverter>()
            .HaveMaxLength(TextoDeNome.TamanhoMaximo);

        // Gravado como texto, com a grafia do enunciado.
        configurationBuilder.Properties<StatusDoPedido>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Evento de domínio nunca é tabela: vira mensagem do outbox na gravação.
        modelBuilder.Ignore<EventoDeDominio>();

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PedidosDbContext).Assembly);

        // Sem conta na sessão, a comparação é com nulo e nenhuma linha volta.
        modelBuilder.Entity<Cliente>().HasQueryFilter(cliente => cliente.ContaId == ContaDaSessao);
        modelBuilder.Entity<Produto>().HasQueryFilter(produto => produto.ContaId == ContaDaSessao);
        modelBuilder.Entity<Pedido>().HasQueryFilter(pedido => pedido.ContaId == ContaDaSessao);
    }
}
