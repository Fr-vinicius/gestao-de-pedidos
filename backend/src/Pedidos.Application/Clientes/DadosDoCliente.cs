using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes;

/// <summary>
/// O nome e o e-mail de um cliente, já conferidos. O cadastro e a alteração recebem os mesmos dados e
/// seguem as mesmas regras.
/// </summary>
internal sealed record DadosDoCliente(NomeDoCliente Nome, Email? Email)
{
    public static Resultado<DadosDoCliente> Criar(string? nome, string? email)
    {
        var nomeConferido = NomeDoCliente.Criar(nome);
        if (nomeConferido.Falhou)
        {
            return nomeConferido.Erro;
        }

        // O e-mail é opcional: sem ele, o cliente fica sem e-mail. Informado, segue a regra de todo e-mail.
        if (email is null)
        {
            return Resultado.Ok(new DadosDoCliente(nomeConferido.Valor, null));
        }

        var emailConferido = Email.Criar(email);

        return emailConferido.Falhou
            ? emailConferido.Erro
            : Resultado.Ok(new DadosDoCliente(nomeConferido.Valor, emailConferido.Valor));
    }
}
