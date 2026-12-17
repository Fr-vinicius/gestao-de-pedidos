using Pedidos.Domain.Comum;

namespace Pedidos.Application.Analises.Ferramentas;

/// <summary>
/// Argumento de ferramenta que não passa na conferência. Nunca vira resposta HTTP: a mensagem volta ao
/// modelo como resultado com erro, para ele corrigir o pedido na volta seguinte.
/// </summary>
public static class ErrosDeArgumento
{
    private const string Codigo = "analises.argumento_invalido";

    public static readonly ErroDeDominio NaoEObjeto =
        ErroDeDominio.Validacao(Codigo, "Argumentos devem ser um objeto JSON.");

    public static readonly ErroDeDominio DatasForaDoPersonalizado =
        ErroDeDominio.Validacao(Codigo, "Campos de e ate só valem com o período personalizado.");

    public static readonly ErroDeDominio DatasDoPersonalizado =
        ErroDeDominio.Validacao(Codigo, "Período personalizado exige de e ate, no formato AAAA-MM-DD.");

    public static readonly ErroDeDominio IntervaloInvertido =
        ErroDeDominio.Validacao(Codigo, "Data de início depois da data de fim. Enviar de anterior ou igual a ate.");

    public static ErroDeDominio CampoDesconhecido(string campo) =>
        ErroDeDominio.Validacao(Codigo, $"Campo {campo} não existe nesta ferramenta.");

    public static ErroDeDominio CampoObrigatorio(string campo) =>
        ErroDeDominio.Validacao(Codigo, $"Campo {campo} é obrigatório.");

    public static ErroDeDominio ValorInvalido(string campo, string aceitos) =>
        ErroDeDominio.Validacao(Codigo, $"Valor inválido em {campo}. Use {aceitos}.");

    public static ErroDeDominio FerramentaDesconhecida(string nome) =>
        ErroDeDominio.Validacao("analises.ferramenta_desconhecida", $"Ferramenta {nome} não existe.");
}
