using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Pedidos.Application.Comum;

namespace Pedidos.Api.Endpoints.Listas;

/// <summary>
/// Como toda lista da API responde: o corpo é só o array, e os totais vão nos headers. Quem não
/// pagina lê o array e ignora os headers.
/// </summary>
internal static class RespostaPaginada
{
    public const string HeaderDoTotal = "X-Total-Count";
    public const string HeaderDaPagina = "X-Pagina";
    public const string HeaderDoTamanho = "X-Tamanho";

    public static Ok<TResponse[]> ParaResposta<T, TResponse>(
        this Pagina<T> pagina,
        HttpResponse resposta,
        Func<T, TResponse> converter)
    {
        resposta.Headers[HeaderDoTotal] = EmTexto(pagina.Total);
        resposta.Headers[HeaderDaPagina] = EmTexto(pagina.Paginacao.Pagina);
        resposta.Headers[HeaderDoTamanho] = EmTexto(pagina.Paginacao.Tamanho);

        return TypedResults.Ok(pagina.Itens.Select(converter).ToArray());
    }

    private static string EmTexto(int numero) => numero.ToString(CultureInfo.InvariantCulture);
}
