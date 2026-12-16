using System.Net;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Idempotencia;

/// <summary>
/// O duplo clique: a mesma requisição chega várias vezes no mesmo instante, com a mesma chave. Uma
/// cria, e cada uma das outras recebe 409 (chegou durante a primeira) ou a resposta guardada (chegou depois).
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class ConcorrenciaDeIdempotenciaTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const int Simultaneas = 12;
    private const int Rodadas = 5;

    [Theory]
    [InlineData(ApiDeCadastrosExtensions.Clientes, "clientes.clientes")]
    [InlineData(ApiDeCadastrosExtensions.Produtos, "catalogo.produtos")]
    public async Task Requisicoes_simultaneas_com_a_mesma_chave_criam_um_recurso_so_e_nenhuma_responde_500(string rota, string tabela)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var corpo = new { nome = "Criado uma vez só", preco = 10.5m };

        // A janela é curta: a disputa é repetida para o teste não passar por sorte.
        for (var rodada = 0; rodada < Rodadas; rodada++)
        {
            var chave = ApiDeCadastrosExtensions.NovaChave();

            var respostas = await Task.WhenAll(Enumerable.Range(0, Simultaneas)
                .Select(_ => cliente.CriarAsync(rota, sessao.AccessToken, corpo, chave)));

            try
            {
                respostas.ShouldAllBe(resposta =>
                    resposta.StatusCode == HttpStatusCode.Created || resposta.StatusCode == HttpStatusCode.Conflict);

                var criadas = respostas.Where(resposta => resposta.StatusCode == HttpStatusCode.Created).ToList();
                criadas.ShouldNotBeEmpty();
                criadas.Count(resposta => !resposta.Headers.Contains(ApiDeCadastrosExtensions.HeaderDeRepeticao)).ShouldBe(1);

                var ids = new List<Guid>();
                foreach (var criada in criadas)
                {
                    ids.Add((await criada.LerJsonAsync()).Id());
                }

                ids.Distinct().ShouldHaveSingleItem();

                foreach (var recusada in respostas.Where(resposta => resposta.StatusCode == HttpStatusCode.Conflict))
                {
                    await recusada.DeveSerProblemaAsync(
                        HttpStatusCode.Conflict,
                        "Requisição com esta Idempotency-Key ainda em andamento. Aguardar e tentar novamente.",
                        codigo: "idempotencia.em_andamento");
                }
            }
            finally
            {
                foreach (var resposta in respostas)
                {
                    resposta.Dispose();
                }
            }
        }

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var gravados = await conexao.UmAsync<int>(
            $"select count(*)::int from {tabela} where conta_id = @conta",
            ("conta", sessao.Conta().Valor));
        var chaves = await conexao.UmAsync<int>(
            "select count(*)::int from plataforma.chaves_idempotencia where conta_id = @conta",
            ("conta", sessao.Conta().Valor));

        gravados.ShouldBe(Rodadas);
        chaves.ShouldBe(Rodadas);
    }
}
