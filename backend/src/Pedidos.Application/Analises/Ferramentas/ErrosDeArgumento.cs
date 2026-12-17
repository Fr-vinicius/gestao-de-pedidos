using Pedidos.Domain.Comum;

namespace Pedidos.Application.Analises.Ferramentas;

/// <summary>
/// Argumento de ferramenta que não passa na conferência. Nunca vira resposta HTTP: a mensagem volta ao
/// modelo como resultado com erro, para ele corrigir o pedido na volta seguinte. Por isso cada mensagem
/// diz o campo, os valores aceitos e um exemplo: sem isso, o modelo repete a mesma chamada.
/// </summary>
public static class ErrosDeArgumento
{
    private const string Codigo = "analises.argumento_invalido";
    private const string ExemploDoPersonalizado = """{"periodo":"personalizado","de":"2026-12-01","ate":"2026-12-15"}""";

    public static readonly ErroDeDominio NaoEObjeto =
        ErroDeDominio.Validacao(Codigo, """Argumentos devem ser um objeto JSON. Exemplo: {"periodo":"tudo"}.""");

    public static readonly ErroDeDominio DatasDoPersonalizado = ErroDeDominio.Validacao(
        Codigo,
        $$"""Período personalizado exige de e ate, no formato AAAA-MM-DD. Exemplo: {{ExemploDoPersonalizado}}. Sem datas, usar outro período, como {"periodo":"tudo"}.""");

    public static readonly ErroDeDominio IntervaloInvertido =
        ErroDeDominio.Validacao(Codigo, "Data de início depois da data de fim. Enviar de anterior ou igual a ate.");

    public static ErroDeDominio CampoDesconhecido(string campo, IEnumerable<string> aceitos) =>
        ErroDeDominio.Validacao(Codigo, $"Campo {campo} não existe nesta ferramenta. Campos aceitos: {string.Join(", ", aceitos)}.");

    public static ErroDeDominio CampoObrigatorio(string campo, IReadOnlyCollection<string> aceitos) =>
        ErroDeDominio.Validacao(Codigo, $"Campo {campo} é obrigatório. Use {string.Join(", ", aceitos)}. Exemplo: {Exemplo(campo, aceitos)}.");

    public static ErroDeDominio OpcaoInvalida(string campo, IReadOnlyCollection<string> aceitos) =>
        ErroDeDominio.Validacao(Codigo, $"Valor inválido em {campo}. Use {string.Join(", ", aceitos)}. Exemplo: {Exemplo(campo, aceitos)}.");

    public static ErroDeDominio InteiroInvalido(string campo, int exemplo) =>
        ErroDeDominio.Validacao(Codigo, $$"""Valor inválido em {{campo}}. Use um número inteiro. Exemplo: {"{{campo}}":{{exemplo}}}.""");

    public static ErroDeDominio DataInvalida(string campo) =>
        ErroDeDominio.Validacao(Codigo, $"Valor inválido em {campo}. Use uma data no formato AAAA-MM-DD. Exemplo: {ExemploDoPersonalizado}.");

    public static ErroDeDominio FerramentaDesconhecida(string nome, IEnumerable<string> existentes) =>
        ErroDeDominio.Validacao("analises.ferramenta_desconhecida", $"Ferramenta {nome} não existe. Usar uma destas: {string.Join(", ", existentes)}.");

    /// <summary>A mesma ferramenta, com os mesmos argumentos, de uma chamada já recusada nesta pergunta.</summary>
    public static ErroDeDominio ChamadaRepetida(ErroDeDominio recusa) => ErroDeDominio.Validacao(
        "analises.chamada_repetida",
        $"Chamada igual a uma já recusada nesta pergunta, não executada. {recusa.Mensagem} Corrigir os argumentos antes de chamar de novo.");

    private static string Exemplo(string campo, IEnumerable<string> aceitos) => $$"""{"{{campo}}":"{{aceitos.First()}}"}""";
}
