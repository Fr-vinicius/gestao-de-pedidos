using System.Text;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>Os headers das mensagens deste sistema, e a leitura deles como o broker os entrega.</summary>
public static class CabecalhosDaMensagem
{
    public const string Traceparent = "traceparent";
    public const string ContaId = "conta_id";
    public const string Versao = "versao";

    /// <summary>Quantas vezes a mensagem já voltou pelo retry. Nasce em zero.</summary>
    public const string Tentativas = "tentativas";

    /// <summary>Por que a mensagem foi para a DLQ ou para o retry: o código do erro, nunca dado da mensagem.</summary>
    public const string Motivo = "motivo";

    /// <summary>Texto chega do broker como bytes em UTF-8.</summary>
    public static string? LerTexto(IDictionary<string, object?>? cabecalhos, string nome) =>
        cabecalhos?.TryGetValue(nome, out var valor) == true
            ? valor switch
            {
                byte[] bytes => Encoding.UTF8.GetString(bytes),
                string texto => texto,
                _ => null,
            }
            : null;

    public static int LerTentativas(IDictionary<string, object?>? cabecalhos) =>
        cabecalhos?.TryGetValue(Tentativas, out var valor) == true
            ? valor switch
            {
                int numero => numero,
                long numero => (int)numero,
                _ => 0,
            }
            : 0;
}
