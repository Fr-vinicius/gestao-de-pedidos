using Pedidos.Application.Analises;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Tests.Analises.Suporte;

/// <summary>O provedor sem a chave configurada: nenhuma conversa abre.</summary>
internal sealed class ModeloDesligado : IModeloDeLinguagem
{
    public bool Ativo => false;

    public Resultado<IConversaComModelo> IniciarConversa(InstrucoesDaConversa instrucoes) => ErrosDePerguntas.Desativado;
}
