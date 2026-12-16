using Pedidos.Domain.Comum;

namespace Pedidos.Application.Comum;

public static class ErrosDeIdempotencia
{
    public static readonly ErroDeDominio ChaveObrigatoria = ErroDeDominio.Validacao(
        "idempotencia.chave_obrigatoria",
        "Header Idempotency-Key obrigatório. Enviar um UUID.");

    public static readonly ErroDeDominio ChaveInvalida = ErroDeDominio.Validacao(
        "idempotencia.chave_invalida",
        "Idempotency-Key inválida. Enviar um UUID.");

    public static readonly ErroDeDominio EmAndamento = ErroDeDominio.Conflito(
        "idempotencia.em_andamento",
        "Requisição com esta Idempotency-Key ainda em andamento. Aguardar e tentar novamente.");

    public static readonly ErroDeDominio ChaveReutilizada = ErroDeDominio.RegraDeNegocio(
        "idempotencia.chave_reutilizada",
        "Idempotency-Key já usada em outra requisição. Gerar uma chave nova.");
}
