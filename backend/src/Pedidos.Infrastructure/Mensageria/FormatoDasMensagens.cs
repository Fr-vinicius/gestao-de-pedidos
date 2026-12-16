using System.Text.Json;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// O corpo das mensagens, do jeito que o outbox grava e quem consome lê: campos em snake_case. Na
/// leitura, campo que falta ou que chega nulo onde o contrato não aceita torna a mensagem ilegível,
/// em vez de virar um valor padrão em silêncio.
/// </summary>
internal static class FormatoDasMensagens
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };
}
