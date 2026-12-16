using Microsoft.Extensions.Time.Testing;
using Pedidos.Application.Clientes;
using Pedidos.Application.Clientes.AlterarCliente;
using Pedidos.Application.Clientes.CadastrarCliente;
using Pedidos.Application.Clientes.ExcluirCliente;
using Pedidos.Application.Clientes.ListarClientes;
using Pedidos.Application.Clientes.ObterCliente;
using Pedidos.Application.Tests.Suporte;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Clientes.Suporte;

/// <summary>Os casos de uso de clientes ligados a portas em memória, com uma conta na sessão.</summary>
internal sealed class AmbienteDeClientes
{
    public static readonly DateTimeOffset Agora = new(2026, 12, 17, 14, 32, 5, TimeSpan.Zero);

    public static readonly ContaId Conta = new(Guid.Parse("0193f6a0-0000-7000-8000-00000000000a"));
    public static readonly ContaId OutraConta = new(Guid.Parse("0193f6a0-0000-7000-8000-00000000000b"));

    public AmbienteDeClientes()
    {
        Sessao = new SessaoFalsa { ContaId = Conta };
        Clientes = new ClientesEmMemoria(Sessao);
    }

    public FakeTimeProvider Relogio { get; } = new(Agora);

    public SessaoFalsa Sessao { get; }

    public ClientesEmMemoria Clientes { get; }

    public GeradorDeIdSequencial Ids { get; } = new();

    public UnidadeDeTrabalhoFalsa UnidadeDeTrabalho { get; } = new();

    public CadastrarClienteHandler Cadastrar => new(Sessao, Clientes, Ids, UnidadeDeTrabalho, Relogio);

    public AlterarClienteHandler Alterar => new(Sessao, Clientes, UnidadeDeTrabalho);

    public ExcluirClienteHandler Excluir => new(Sessao, Clientes, UnidadeDeTrabalho);

    public ObterClienteHandler Obter => new(Sessao, new ConsultaDeClientesEmMemoria(Clientes));

    public ListarClientesHandler Listar => new(Sessao, new ConsultaDeClientesEmMemoria(Clientes));

    /// <summary>Cadastra pela conta pedida e volta à conta de antes. Zera a contagem de gravações.</summary>
    public async Task<ClienteCadastrado> ComClienteAsync(string nome = "Maria Souza", string? email = null, ContaId? conta = null)
    {
        var contaDaSessao = Sessao.ContaId;
        Sessao.ContaId = conta ?? contaDaSessao;

        var resultado = await Cadastrar.ExecutarAsync(new CadastrarClienteComando(nome, email), CancellationToken.None);

        resultado.Erro.ShouldBeNull();
        Sessao.ContaId = contaDaSessao;
        UnidadeDeTrabalho.Zerar();

        return resultado.Valor;
    }
}
