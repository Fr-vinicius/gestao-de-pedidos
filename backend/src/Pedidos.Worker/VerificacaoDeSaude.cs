namespace Pedidos.Worker;

// A imagem runtime não traz curl e o worker não abre porta: o HEALTHCHECK do contêiner chama o próprio
// executável com --healthcheck, que só confere se o batimento do worker em execução está em dia.
public static class VerificacaoDeSaude
{
    public const string Argumento = "--healthcheck";

    public static bool FoiSolicitada(string[] args) => args.Contains(Argumento);

    public static int Executar(ArquivoDeBatimento arquivo, TimeProvider relogio) =>
        arquivo.EstaEmDia(relogio.GetUtcNow()) ? 0 : 1;
}
