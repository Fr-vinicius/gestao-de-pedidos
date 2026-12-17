namespace Pedidos.Application.Analises.ObterStatusDasPerguntas;

/// <summary>Se o módulo de perguntas responde: desligado, a tela mostra o painel desativado sem esperar a primeira pergunta.</summary>
public sealed record StatusDasPerguntas(bool Ativo);
