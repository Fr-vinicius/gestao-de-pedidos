namespace Pedidos.ArchitectureTests;

/// <summary>Um tipo chamando um método de outro, lido do código compilado.</summary>
internal sealed record Chamada(string Chamador, string TipoChamado, string MetodoChamado);
