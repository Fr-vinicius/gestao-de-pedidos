using System.ComponentModel.DataAnnotations;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

/// <summary>
/// Confere um campo da requisição com a regra que o domínio já tem, e devolve a mensagem do domínio.
/// A regra e o texto ficam num lugar só: a borda só acrescenta de qual campo é o erro.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public abstract class RegraDoDominioAttribute : ValidationAttribute
{
    protected abstract Resultado Conferir(string? valor);

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var resultado = Conferir(value as string);

        return resultado.Falhou
            ? new ValidationResult(resultado.Erro.Mensagem, [validationContext.MemberName ?? string.Empty])
            : ValidationResult.Success;
    }
}
