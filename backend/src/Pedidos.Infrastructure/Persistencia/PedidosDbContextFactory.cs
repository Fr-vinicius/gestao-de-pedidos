using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Pedidos.Domain.Comum;
using Pedidos.Infrastructure.Persistencia.Interceptors;

namespace Pedidos.Infrastructure.Persistencia;

/// <summary>
/// Monta o contexto de quem cuida da estrutura do banco: a ferramenta dotnet-ef, ao gerar uma
/// migration, e o Migrator, ao aplicar. Não tem conta nem interceptors. O Migrator também semeia os
/// dados de demonstração, e para isso há o contexto de uma conta.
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

    /// <summary>
    /// O contexto de quem semeia os dados de uma conta sem passar pela API. A conta vai na conexão, para
    /// o Row Level Security aceitar a gravação, e nas linhas que não a têm no domínio. Fica sem o
    /// interceptor de eventos: o que é gravado por aqui não gera mensagem no outbox.
    /// </summary>
    public static PedidosDbContext CriarParaAConta(string connectionString, ContaId conta)
    {
        var contaAtual = new ContaFixa(conta);
        var opcoes = new DbContextOptionsBuilder<PedidosDbContext>();
        opcoes.UsarPostgres(connectionString).AddInterceptors(
            new ContaNaConexaoInterceptor(contaAtual),
            new IsolamentoPorContaInterceptor(contaAtual));

        return new PedidosDbContext(opcoes.Options, contaAtual);
    }
}
