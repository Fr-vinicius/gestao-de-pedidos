using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Pedidos.Infrastructure.Persistencia;

/// <summary>
/// Monta o contexto de quem cuida da estrutura do banco: a ferramenta dotnet-ef, ao gerar uma
/// migration, e o Migrator, ao aplicar. Não tem conta nem interceptors.
/// </summary>
public sealed class PedidosDbContextFactory : IDesignTimeDbContextFactory<PedidosDbContext>
{
    // Gerar uma migration só lê o modelo: esta conexão nunca é aberta.
    private const string ConexaoSoParaOModelo = "Host=localhost;Database=pedidos";

    public PedidosDbContext CreateDbContext(string[] args) => Criar(ConexaoSoParaOModelo);

    public static PedidosDbContext Criar(string connectionString)
    {
        var opcoes = new DbContextOptionsBuilder<PedidosDbContext>();
        opcoes.UsarPostgres(connectionString);

        return new PedidosDbContext(opcoes.Options, new SemConta());
    }
}
