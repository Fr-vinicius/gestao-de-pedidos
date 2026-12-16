namespace Pedidos.Worker;

/// <summary>
/// O arquivo que o worker renova enquanto está saudável. O healthcheck do contêiner confere a idade
/// dele: arquivo ausente ou velho é worker fora do ar, travado ou sem banco ou broker.
/// </summary>
public sealed record ArquivoDeBatimento(string Caminho)
{
    /// <summary>De quanto em quanto tempo as verificações rodam e o arquivo é renovado.</summary>
    public static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(5);

    /// <summary>Batimento mais velho que isto já perdeu duas renovações seguidas.</summary>
    public static readonly TimeSpan Validade = TimeSpan.FromSeconds(15);

    public static readonly ArquivoDeBatimento Padrao = new(Path.Combine(Path.GetTempPath(), "pedidos-worker.saudavel"));

    public bool EstaEmDia(DateTimeOffset agora) =>
        File.Exists(Caminho) && agora - File.GetLastWriteTimeUtc(Caminho) <= Validade;
}
