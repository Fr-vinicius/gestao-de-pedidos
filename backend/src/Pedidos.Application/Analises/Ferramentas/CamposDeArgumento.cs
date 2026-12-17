using System.Text.Json;
using System.Text.Json.Nodes;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Analises.Ferramentas;

/// <summary>
/// Os campos que as ferramentas aceitam, cada um com o nome, os valores permitidos e o trecho de JSON
/// Schema. O schema que o modelo vê e a conferência do servidor saem das mesmas listas: um valor novo
/// não fica aceito num e recusado no outro.
/// </summary>
public static class CamposDeArgumento
{
    public const string Status = "status";
    public const string Periodo = "periodo";
    public const string De = "de";
    public const string Ate = "ate";
    public const string Ordem = "ordem";
    public const string Limite = "limite";
    public const string Criterio = "criterio";

    public static readonly IReadOnlyDictionary<string, StatusDoPedido> StatusDosPedidos =
        Enum.GetValues<StatusDoPedido>().ToDictionary(status => status.ToString());

    public static readonly IReadOnlyDictionary<string, PeriodoDeAnalise> Periodos = new Dictionary<string, PeriodoDeAnalise>
    {
        ["hoje"] = PeriodoDeAnalise.Hoje,
        ["ontem"] = PeriodoDeAnalise.Ontem,
        ["ultimos_7_dias"] = PeriodoDeAnalise.Ultimos7Dias,
        ["este_mes"] = PeriodoDeAnalise.EsteMes,
        ["mes_passado"] = PeriodoDeAnalise.MesPassado,
        ["tudo"] = PeriodoDeAnalise.Tudo,
        ["personalizado"] = PeriodoDeAnalise.Personalizado,
    };

    public static readonly IReadOnlyDictionary<string, OrdemDaLista> Ordens = new Dictionary<string, OrdemDaLista>
    {
        ["mais_recentes"] = OrdemDaLista.MaisRecentes,
        ["mais_antigos"] = OrdemDaLista.MaisAntigos,
        ["maior_valor"] = OrdemDaLista.MaiorValor,
        ["menor_valor"] = OrdemDaLista.MenorValor,
    };

    public static readonly IReadOnlyDictionary<string, CriterioDoRanking> Criterios = new Dictionary<string, CriterioDoRanking>
    {
        ["quantidade"] = CriterioDoRanking.Quantidade,
        ["valor"] = CriterioDoRanking.Valor,
    };

    /// <summary>O status, com o que a pergunta diz ligado ao valor: "pendentes" é Pendente, e assim por diante.</summary>
    public static (string Nome, JsonObject Esquema) CampoDeStatus(string descricao) =>
        (Status, Opcoes(
            StatusDosPedidos.Keys,
            $"{descricao} Pergunta sobre pedidos pendentes, em processamento ou finalizados envia Pendente, Processando ou Finalizado."));

    /// <summary>
    /// O período e as duas datas do personalizado, que toda ferramenta aceita. As descrições dizem que as
    /// datas só valem no personalizado: nos outros períodos o servidor as ignora.
    /// </summary>
    public static IEnumerable<(string Nome, JsonObject Esquema)> CamposDoPeriodo() =>
    [
        (Periodo, Opcoes(
            Periodos.Keys,
            "Período pela data de criação do pedido, no fuso America/Sao_Paulo. Escolher pelo nome; o servidor calcula as datas. Pergunta sem período usa tudo.")),
        (De, Data("Primeiro dia, AAAA-MM-DD. Obrigatório com periodo personalizado; com os outros períodos, ignorado.")),
        (Ate, Data("Último dia, AAAA-MM-DD. Obrigatório com periodo personalizado; com os outros períodos, ignorado. Depois de hoje, vale hoje.")),
    ];

    public static (string Nome, JsonObject Esquema) CampoDeOrdem() =>
        (Ordem, Opcoes(Ordens.Keys, "Ordem da lista. Sem ordem, os mais recentes primeiro."));

    public static (string Nome, JsonObject Esquema) CampoDeCriterio() =>
        (Criterio, Opcoes(Criterios.Keys, "Ordenar por quantidade de pedidos ou por valor somado."));

    public static (string Nome, JsonObject Esquema) CampoDeLimite(int padrao, int maximo) =>
        (Limite, new JsonObject
        {
            ["type"] = "integer",
            ["description"] = $"Quantos itens devolver, de 1 a {maximo}. Sem limite, {padrao}. Acima de {maximo}, o servidor devolve {maximo}.",
        });

    /// <summary>
    /// O schema estrito: nenhum campo além dos listados, os obrigatórios marcados e declarados antes dos
    /// opcionais, cada grupo na ordem recebida.
    /// </summary>
    /// <remarks>
    /// Com strict, o modelo escreve os campos na ordem do schema, e o opcional declarado antes do
    /// obrigatório deixa de ser alcançável: visto com a chave em 17/12/2026, o status antes do periodo
    /// nunca chegava, e no lugar dele vinha um "ate" com data inventada. O custo é a ordem não ser a de
    /// leitura (periodo antes de status), e por isso ela é imposta aqui, para toda ferramenta.
    /// </remarks>
    public static JsonElement Esquema(IEnumerable<string> obrigatorios, IEnumerable<(string Nome, JsonObject Esquema)> campos)
    {
        var exigidos = obrigatorios.ToList();
        var propriedades = new JsonObject();
        foreach (var (nome, esquema) in campos.OrderBy(campo => exigidos.Contains(campo.Nome) ? 0 : 1))
        {
            propriedades[nome] = esquema;
        }

        return JsonSerializer.SerializeToElement(new JsonObject
        {
            ["type"] = "object",
            ["properties"] = propriedades,
            ["required"] = new JsonArray([.. exigidos.Select(nome => JsonValue.Create(nome))]),
            ["additionalProperties"] = false,
        });
    }

    private static JsonObject Opcoes(IEnumerable<string> valores, string descricao) => new()
    {
        ["type"] = "string",
        ["enum"] = new JsonArray([.. valores.Select(valor => JsonValue.Create(valor))]),
        ["description"] = descricao,
    };

    private static JsonObject Data(string descricao) => new()
    {
        ["type"] = "string",
        ["format"] = "date",
        ["description"] = descricao,
    };
}
