using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes.ListarClientes;

/// <summary>
/// A ordem da lista de clientes, lida do formato campo:direcao (por exemplo, email:desc). Sem ordem
/// informada, a lista sai por nome, de A a Z.
/// </summary>
public sealed record OrdemDeClientes
{
    public static readonly OrdemDeClientes Padrao = new(CampoDeOrdemDeClientes.Nome, decrescente: false);

    // Os nomes dos campos são os do JSON do cliente.
    private static readonly Dictionary<string, CampoDeOrdemDeClientes> Campos = new(StringComparer.Ordinal)
    {
        ["nome"] = CampoDeOrdemDeClientes.Nome,
        ["email"] = CampoDeOrdemDeClientes.Email,
        ["criado_em"] = CampoDeOrdemDeClientes.CriadoEm,
    };

    private OrdemDeClientes(CampoDeOrdemDeClientes campo, bool decrescente)
    {
        Campo = campo;
        Decrescente = decrescente;
    }

    public CampoDeOrdemDeClientes Campo { get; }

    public bool Decrescente { get; }

    public static Resultado<OrdemDeClientes> Criar(string? ordem)
    {
        if (string.IsNullOrWhiteSpace(ordem))
        {
            return Resultado.Ok(Padrao);
        }

        return FormatoDeOrdem.TentarLer(ordem, Campos, out var campo, out var decrescente)
            ? Resultado.Ok(new OrdemDeClientes(campo, decrescente))
            : ErrosDeFiltroDeClientes.OrdemInvalida;
    }
}
