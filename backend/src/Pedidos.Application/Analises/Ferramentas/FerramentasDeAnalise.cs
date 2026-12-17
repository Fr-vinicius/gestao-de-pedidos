using System.Text.Encodings.Web;
using System.Text.Json;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Analises.Ferramentas;

/// <summary>
/// As ferramentas que o modelo pode pedir, todas de leitura. Executa o pedido pelo nome e devolve o
/// resultado em JSON; ferramenta que não existe é recusada como argumento inválido.
/// </summary>
public sealed class FerramentasDeAnalise
{
    // Os acentos e o "R$" ficam como estão: o modelo lê e repete o texto, e não um "ç".
    private static readonly JsonSerializerOptions Formato = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly Dictionary<string, IFerramentaDeAnalise> _porNome;

    public FerramentasDeAnalise(IConsultaDeAnalises consulta, TimeProvider relogio)
    {
        var calendario = new CalendarioDeAnalise(relogio);
        IFerramentaDeAnalise[] todas =
        [
            new ContagemDePedidos(consulta, calendario),
            new SomaDoValor(consulta, calendario),
            new TempoMedioDeAprovacao(consulta, calendario),
            new ListaDePedidos(consulta, calendario),
            RankingDeCadastros.DeProdutos(consulta, calendario),
            RankingDeCadastros.DeClientes(consulta, calendario),
        ];

        Definicoes = [.. todas.Select(ferramenta => ferramenta.Definicao)];
        _porNome = todas.ToDictionary(ferramenta => ferramenta.Definicao.Nome);
    }

    public IReadOnlyList<DefinicaoDeFerramenta> Definicoes { get; }

    public async Task<Resultado<JsonElement>> ExecutarAsync(PedidoDeFerramenta pedido, CancellationToken cancellationToken)
    {
        if (!_porNome.TryGetValue(pedido.Nome, out var ferramenta))
        {
            return ErrosDeArgumento.FerramentaDesconhecida(pedido.Nome, _porNome.Keys);
        }

        var resultado = await ferramenta.ExecutarAsync(pedido.Argumentos, cancellationToken);

        return resultado.Falhou
            ? resultado.Erro
            : Resultado.Ok(JsonSerializer.SerializeToElement(resultado.Valor, Formato));
    }

    /// <summary>O JSON que volta ao modelo, com o texto legível.</summary>
    public static string Escrever(object conteudo) => JsonSerializer.Serialize(conteudo, Formato);
}
