using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Pedidos.ArchitectureTests;

/// <summary>
/// Lê o código compilado e lista quem chama o quê. Serve às regras que a análise de dependência entre
/// tipos não alcança: ler uma propriedade que devolve um enum não deixa o enum como dependência de
/// quem lê, porque o valor comparado vira um número no código compilado.
/// </summary>
internal static class ChamadasDoAssembly
{
    public static IReadOnlyList<Chamada> Listar(Assembly assembly)
    {
        using var definicao = AssemblyDefinition.ReadAssembly(assembly.Location);

        return definicao.MainModule.GetTypes()
            .SelectMany(tipo => tipo.Methods.Where(metodo => metodo.HasBody).Select(metodo => (Tipo: tipo, Metodo: metodo)))
            .SelectMany(item => item.Metodo.Body.Instructions
                .Select(instrucao => instrucao.Operand)
                .OfType<MethodReference>()
                .Select(chamado => new Chamada(
                    TipoDeFora(item.Tipo).FullName,
                    chamado.DeclaringType.FullName,
                    chamado.Name)))
            .ToList();
    }

    // Lambda e método assíncrono viram tipos aninhados gerados pelo compilador: quem responde é o tipo que os contém.
    private static TypeDefinition TipoDeFora(TypeDefinition tipo) =>
        tipo.DeclaringType is null ? tipo : TipoDeFora(tipo.DeclaringType);
}
