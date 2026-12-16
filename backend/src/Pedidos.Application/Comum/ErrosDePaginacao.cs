using Pedidos.Domain.Comum;

namespace Pedidos.Application.Comum;

public static class ErrosDePaginacao
{
    public static readonly ErroDeDominio PaginaInvalida = ErroDeDominio.Validacao(
        "paginacao.pagina_invalida",
        $"Página inválida. Use um número de {Paginacao.PrimeiraPagina} a {Paginacao.UltimaPagina}.");

    public static readonly ErroDeDominio TamanhoInvalido = ErroDeDominio.Validacao(
        "paginacao.tamanho_invalido",
        $"Tamanho inválido. Use um número de 1 a {Paginacao.TamanhoMaximo}.");
}
