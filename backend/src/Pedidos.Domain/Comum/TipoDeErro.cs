namespace Pedidos.Domain.Comum;

/// <summary>
/// A natureza de um erro de domínio. É o que permite um tratamento só em todo o sistema: quem
/// converte o erro em resposta olha o tipo, e nunca o código.
/// </summary>
public enum TipoDeErro
{
    /// <summary>Um dado informado está fora do formato ou do limite.</summary>
    Validacao,

    /// <summary>Os dados são válidos, mas a operação não é permitida no estado atual.</summary>
    RegraDeNegocio,

    /// <summary>O que foi pedido não existe para esta conta.</summary>
    NaoEncontrado,

    /// <summary>A operação esbarra em outra que já aconteceu ou está em andamento.</summary>
    Conflito,

    /// <summary>A sessão não vale mais ou as credenciais não conferem.</summary>
    NaoAutorizado,

    /// <summary>Um serviço de que a operação depende está desligado ou não respondeu a tempo.</summary>
    Indisponivel,
}
