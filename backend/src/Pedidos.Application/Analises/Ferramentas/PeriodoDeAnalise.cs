namespace Pedidos.Application.Analises.Ferramentas;

/// <summary>Os períodos que o modelo escolhe pelo nome. A conta de datas é sempre do servidor.</summary>
public enum PeriodoDeAnalise
{
    Hoje,
    Ontem,
    Ultimos7Dias,
    EsteMes,
    MesPassado,
    Tudo,
    Personalizado,
}
