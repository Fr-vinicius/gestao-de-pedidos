using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;
using Pedidos.Infrastructure.Persistencia;

namespace Pedidos.Migrator;

/// <summary>
/// Seed opcional: clientes, produtos e pedidos para as contas de demonstração. Roda a cada subida, então
/// conta que já tem pedido é deixada como está.
/// </summary>
/// <remarks>
/// Os pedidos passam pelo agregado e já nascem Finalizado, com o histórico completo. São gravados sem o
/// interceptor de eventos, e por isso não deixam mensagem no outbox: o publicador e o worker nunca
/// recebem um pedido de demonstração para processar.
/// </remarks>
public static class DadosDeDemonstracao
{
    // Entre um pedido e o seguinte. Com doze pedidos, o mais antigo fica a pouco mais de seis dias.
    private static readonly TimeSpan IntervaloEntrePedidos = TimeSpan.FromHours(13);
    private static readonly TimeSpan IdadeDoPedidoMaisNovo = TimeSpan.FromHours(2);
    private static readonly TimeSpan IdadeDosCadastros = TimeSpan.FromDays(7);

    // O caminho do worker: Processando logo depois da criação e Finalizado depois da espera.
    private static readonly TimeSpan AteProcessar = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan AteFinalizar = TimeSpan.FromSeconds(6);

    /// <summary>Devolve quantos pedidos foram criados nesta execução.</summary>
    public static async Task<Resultado<int>> CriarAsync(
        string connectionString,
        IConfiguration configuracao,
        TimeProvider relogio,
        CancellationToken cancellationToken = default)
    {
        var agora = relogio.GetUtcNow();
        var criados = 0;

        foreach (var pedida in ContasDoSeed.Ler(configuracao))
        {
            var email = Email.Criar(pedida.Email);
            if (email.Falhou)
            {
                return email.Erro;
            }

            if (await ContaDoUsuarioAsync(connectionString, email.Valor, cancellationToken) is not { } conta)
            {
                continue;
            }

            // As tabelas de negócio têm Row Level Security: só o contexto da própria conta enxerga e grava.
            await using var contexto = PedidosDbContextFactory.CriarParaAConta(connectionString, conta);
            if (await contexto.Pedidos.AnyAsync(cancellationToken))
            {
                continue;
            }

            var pedidos = MontarPedidos(conta, CatalogoDeDemonstracao.Da(pedida.Numero), agora, contexto);
            if (pedidos.Falhou)
            {
                return pedidos.Erro;
            }

            await contexto.SaveChangesAsync(cancellationToken);
            criados += pedidos.Valor;
        }

        return Resultado.Ok(criados);
    }

    // Contas e usuários não têm Row Level Security: quem acha a conta é o contexto sem sessão.
    private static async Task<ContaId?> ContaDoUsuarioAsync(
        string connectionString,
        Email email,
        CancellationToken cancellationToken)
    {
        await using var contexto = PedidosDbContextFactory.Criar(connectionString);

        return await contexto.Usuarios
            .Where(usuario => usuario.Email == email)
            .Select(usuario => (ContaId?)usuario.ContaId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static Resultado<int> MontarPedidos(
        ContaId conta,
        CatalogoDeDemonstracao catalogo,
        DateTimeOffset agora,
        PedidosDbContext contexto)
    {
        var cadastradoEm = agora - IdadeDosCadastros;

        var clientes = new List<Cliente>();
        foreach (var (nome, endereco) in catalogo.Clientes)
        {
            var cliente = MontarCliente(conta, nome, endereco, cadastradoEm);
            if (cliente.Falhou)
            {
                return cliente.Erro;
            }

            clientes.Add(cliente.Valor);
        }

        var produtos = new List<Produto>();
        foreach (var (nome, preco) in catalogo.Produtos)
        {
            var produto = MontarProduto(conta, nome, preco, cadastradoEm);
            if (produto.Falhou)
            {
                return produto.Erro;
            }

            produtos.Add(produto.Valor);
        }

        var vendas = CatalogoDeDemonstracao.Pedidos;
        var pedidos = new List<Pedido>();
        for (var posicao = 0; posicao < vendas.Count; posicao++)
        {
            var criadoEm = agora - IdadeDoPedidoMaisNovo - (IntervaloEntrePedidos * (vendas.Count - 1 - posicao));
            var pedido = MontarPedidoFinalizado(
                conta,
                clientes[vendas[posicao].Cliente],
                produtos[vendas[posicao].Produto],
                criadoEm);
            if (pedido.Falhou)
            {
                return pedido.Erro;
            }

            pedidos.Add(pedido.Valor);
        }

        contexto.AddRange(clientes);
        contexto.AddRange(produtos);
        contexto.AddRange(pedidos);

        return Resultado.Ok(pedidos.Count);
    }

    private static Resultado<Cliente> MontarCliente(ContaId conta, string nome, string? endereco, DateTimeOffset quando)
    {
        var nomeConferido = NomeDoCliente.Criar(nome);
        if (nomeConferido.Falhou)
        {
            return nomeConferido.Erro;
        }

        Email? email = null;
        if (endereco is not null)
        {
            var emailConferido = Email.Criar(endereco);
            if (emailConferido.Falhou)
            {
                return emailConferido.Erro;
            }

            email = emailConferido.Valor;
        }

        return Resultado.Ok(Cliente.Cadastrar(new ClienteId(Guid.CreateVersion7(quando)), conta, nomeConferido.Valor, email, quando));
    }

    private static Resultado<Produto> MontarProduto(ContaId conta, string nome, decimal preco, DateTimeOffset quando)
    {
        var nomeConferido = NomeDoProduto.Criar(nome);
        if (nomeConferido.Falhou)
        {
            return nomeConferido.Erro;
        }

        var precoConferido = Dinheiro.Criar(preco);

        return precoConferido.Falhou
            ? precoConferido.Erro
            : Resultado.Ok(Produto.Cadastrar(
                new ProdutoId(Guid.CreateVersion7(quando)),
                conta,
                nomeConferido.Valor,
                precoConferido.Valor,
                quando));
    }

    // Nada muda o status por fora do agregado: o pedido de demonstração percorre a mesma sequência de
    // qualquer pedido, Pendente, Processando e Finalizado.
    private static Resultado<Pedido> MontarPedidoFinalizado(ContaId conta, Cliente cliente, Produto produto, DateTimeOffset criadoEm)
    {
        var pedido = Pedido.Criar(
            new PedidoId(Guid.CreateVersion7(criadoEm)),
            conta,
            new ClienteDoPedido(cliente.Id, cliente.Nome),
            new ProdutoDoPedido(produto.Id, produto.Nome, produto.Preco),
            produto.Preco,
            criadoEm);

        var processando = pedido.IniciarProcessamento(criadoEm + AteProcessar);
        if (processando.Falhou)
        {
            return processando.Erro;
        }

        var finalizado = pedido.Finalizar(criadoEm + AteFinalizar);

        return finalizado.Falhou ? finalizado.Erro : Resultado.Ok(pedido);
    }
}
