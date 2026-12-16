using System.ComponentModel.DataAnnotations;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Pedidos;

/// <summary>
/// Confere, no campo de texto, que cliente ou produto chegou por exatamente uma das formas (o nome ou o
/// id). Fica no campo, e não no pedido inteiro, porque a validação só confere o objeto inteiro quando
/// todos os campos passam: assim um corpo vazio responde todos os erros de uma vez. A regra é a do caso
/// de uso.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public abstract class FormaDeInformarValidaAttribute : ValidationAttribute
{
    protected abstract Resultado Conferir(CriarPedidoRequest requisicao);

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        // Só existe para o pedido. Em outro request é defeito de programação, e não entrada inválida.
        var requisicao = validationContext.ObjectInstance as CriarPedidoRequest
            ?? throw new InvalidOperationException($"{GetType().Name} só se aplica a {nameof(CriarPedidoRequest)}.");

        var resultado = Conferir(requisicao);

        return resultado.Falhou
            ? new ValidationResult(resultado.Erro.Mensagem, [validationContext.MemberName ?? string.Empty])
            : ValidationResult.Success;
    }
}
