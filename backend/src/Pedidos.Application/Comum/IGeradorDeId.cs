namespace Pedidos.Application.Comum;

/// <summary>Gera os ids dos agregados (UUID v7). É uma porta para os testes controlarem os ids.</summary>
public interface IGeradorDeId
{
    Guid Novo();
}
