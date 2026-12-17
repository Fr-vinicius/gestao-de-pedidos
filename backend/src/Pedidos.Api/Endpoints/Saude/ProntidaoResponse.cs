using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Pedidos.Api.Endpoints.Saude;

/// <summary>
/// O resultado somado e o de cada dependência. Só o nome e o estado: a rota é pública, e a mensagem
/// da falha pode trazer endereço e usuário do banco ou do broker.
/// </summary>
public sealed record ProntidaoResponse(string Status, IReadOnlyList<VerificacaoResponse> Verificacoes)
{
    public static ProntidaoResponse De(HealthReport relatorio) => new(
        relatorio.Status.ToString(),
        [.. relatorio.Entries.Select(entrada => new VerificacaoResponse(entrada.Key, entrada.Value.Status.ToString()))]);
}

public sealed record VerificacaoResponse(string Nome, string Status);
