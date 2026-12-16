using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo;

/// <summary>
/// O nome e o preço de um produto, já conferidos. O cadastro e a alteração recebem os mesmos dados e
/// seguem as mesmas regras.
/// </summary>
internal sealed record DadosDoProduto(NomeDoProduto Nome, Dinheiro Preco)
{
    public static Resultado<DadosDoProduto> Criar(string? nome, decimal? preco)
    {
        var nomeConferido = NomeDoProduto.Criar(nome);
        if (nomeConferido.Falhou)
        {
            return nomeConferido.Erro;
        }

        if (preco is null)
        {
            return ErrosDeNome.Obrigatorio;
        }

        var precoConferido = Dinheiro.Criar(preco.Value);

        return precoConferido.Falhou
            ? precoConferido.Erro
            : Resultado.Ok(new DadosDoProduto(nomeConferido.Valor, precoConferido.Valor));
    }
}
