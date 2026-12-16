using Pedidos.Domain.Comum;

namespace Pedidos.Application.Pedidos.CriarPedido;

public static class ErrosDeCriarPedido
{
    public const string DadoDoCampo = "campo";
    public const string DadoDosCandidatos = "candidatos";

    public const string CodigoDeClienteAmbiguo = "pedido.cliente_ambiguo";
    public const string CodigoDeProdutoAmbiguo = "pedido.produto_ambiguo";

    private const string CampoDoCliente = "cliente";
    private const string CampoDoProduto = "produto";

    public static readonly ErroDeDominio ClienteNaoInformado = ErroDeDominio.Validacao(
        "pedido.cliente_nao_informado",
        "Cliente não informado. Enviar cliente ou cliente_id.");

    public static readonly ErroDeDominio ClienteEmDuasFormas = ErroDeDominio.Validacao(
        "pedido.cliente_em_duas_formas",
        "Cliente informado de duas formas. Enviar só cliente ou só cliente_id.");

    public static readonly ErroDeDominio ProdutoNaoInformado = ErroDeDominio.Validacao(
        "pedido.produto_nao_informado",
        "Produto não informado. Enviar produto ou produto_id.");

    public static readonly ErroDeDominio ProdutoEmDuasFormas = ErroDeDominio.Validacao(
        "pedido.produto_em_duas_formas",
        "Produto informado de duas formas. Enviar só produto ou só produto_id.");

    /// <summary>O nome não basta: o erro leva os cadastros da própria conta com aquele nome, para quem chamou escolher o id.</summary>
    public static ErroDeDominio ClienteAmbiguo(IReadOnlyList<ClienteCandidato> candidatos) =>
        ErroDeDominio.RegraDeNegocio(CodigoDeClienteAmbiguo, "Mais de um cliente com esse nome.") with
        {
            Detalhe = "Informar cliente_id.",
            Dados = new Dictionary<string, object?>
            {
                [DadoDoCampo] = CampoDoCliente,
                [DadoDosCandidatos] = candidatos,
            },
        };

    /// <summary>O nome não basta: o erro leva os cadastros da própria conta com aquele nome, para quem chamou escolher o id.</summary>
    public static ErroDeDominio ProdutoAmbiguo(IReadOnlyList<ProdutoCandidato> candidatos) =>
        ErroDeDominio.RegraDeNegocio(CodigoDeProdutoAmbiguo, "Mais de um produto com esse nome.") with
        {
            Detalhe = "Informar produto_id.",
            Dados = new Dictionary<string, object?>
            {
                [DadoDoCampo] = CampoDoProduto,
                [DadoDosCandidatos] = candidatos,
            },
        };
}
