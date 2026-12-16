using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Pedidos.Api.Middlewares;

/// <summary>
/// O header não é parâmetro de nenhum handler, então o contrato não o enxergaria sozinho. Quem gera
/// o cliente a partir do OpenAPI precisa saber que ele é obrigatório.
/// </summary>
internal sealed class ChaveDeIdempotenciaNoContrato : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (context.Description.ActionDescriptor.EndpointMetadata.OfType<ExigeChaveDeIdempotencia>().Any())
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = CabecalhosDeIdempotencia.Chave,
                In = ParameterLocation.Header,
                Required = true,
                Description = "UUID gerado por quem chama. O reenvio com a mesma chave recebe a mesma resposta.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" },
            });
        }

        return Task.CompletedTask;
    }
}
