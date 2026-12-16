namespace Pedidos.Infrastructure.Persistencia.Plataforma;

public enum SituacaoDaChave
{
    /// <summary>A requisição que trouxe a chave ainda não terminou.</summary>
    EmAndamento = 1,

    /// <summary>A requisição terminou, e a resposta está guardada para o reenvio.</summary>
    Concluida = 2,
}
