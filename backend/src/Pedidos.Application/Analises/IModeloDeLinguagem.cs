using Pedidos.Domain.Comum;

namespace Pedidos.Application.Analises;

/// <summary>
/// O provedor de linguagem natural. Fica atrás desta porta para o caso de uso conduzir o laço de
/// ferramentas sem conhecer o SDK, e para os testes trocarem o provedor por um roteiro fixo.
/// </summary>
public interface IModeloDeLinguagem
{
    /// <summary>Se o provedor está configurado. Responde sem chamar o provedor.</summary>
    bool Ativo { get; }

    /// <summary>Abre a conversa de uma pergunta. Sem o provedor configurado, o módulo está desligado.</summary>
    Resultado<IConversaComModelo> IniciarConversa(InstrucoesDaConversa instrucoes);
}
