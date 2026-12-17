namespace Pedidos.Application.Analises;

/// <summary>Por que o modelo parou de escrever numa volta. É o que se confere antes de ler o conteúdo.</summary>
public enum FimDaVolta
{
    /// <summary>A resposta está completa.</summary>
    Resposta,

    /// <summary>O modelo pediu ferramentas e espera os resultados.</summary>
    Ferramentas,

    /// <summary>O provedor recusou a pergunta.</summary>
    Recusa,

    /// <summary>A resposta bateu no limite de tamanho e ficou cortada.</summary>
    Cortada,
}
