using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Pedidos.Domain.Comum;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Pedidos;

[Collection(ColecaoDeBanco.Nome)]
public sealed class DetalheDoPedidoTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string NaoEncontrado = "Pedido não encontrado.";
    private const string CodigoDeNaoEncontrado = "pedido.nao_encontrado";

    [Fact]
    public async Task Detalhe_de_pedido_novo_traz_o_pedido_do_post_e_o_historico_com_o_pendente()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var criado = await cliente.CriarPedidoEmTextoAsync(sessao);

        using var resposta = await cliente.ObterAsync($"/orders/{criado.Id()}", sessao.AccessToken);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        var detalhe = await resposta.LerJsonAsync();
        detalhe.EnumerateObject().Select(campo => campo.Name)
            .ShouldBe(["id", "cliente", "produto", "cliente_id", "produto_id", "valor", "status", "data_criacao", "historico"]);
        foreach (var campo in criado.EnumerateObject())
        {
            detalhe.GetProperty(campo.Name).GetRawText().ShouldBe(campo.Value.GetRawText());
        }

        var linha = detalhe.GetProperty("historico").EnumerateArray().ShouldHaveSingleItem();
        linha.EnumerateObject().Select(campo => campo.Name).ShouldBe(["status_anterior", "status_novo", "ocorrido_em"]);
        linha.GetProperty("status_anterior").ValueKind.ShouldBe(JsonValueKind.Null);
        linha.GetProperty("status_novo").GetString().ShouldBe("Pendente");
        linha.GetProperty("ocorrido_em").GetString().ShouldBe(criado.GetProperty("data_criacao").GetString());
    }

    [Fact]
    public async Task Detalhe_de_pedido_finalizado_traz_o_historico_completo_na_ordem_dos_status()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var criado = await cliente.CriarPedidoEmTextoAsync(sessao);
        var criadoEm = criado.GetProperty("data_criacao").GetDateTimeOffset();

        // Como o worker fará, pelo agregado: Processando um segundo depois e Finalizado cinco depois disso.
        await using (var sessaoDeBanco = banco.AbrirSessao(sessao.Conta(), relogio: new FakeTimeProvider(criadoEm)))
        {
            var pedido = await sessaoDeBanco.Contexto.Pedidos.SingleAsync(p => p.Id == new PedidoId(criado.Id()));
            pedido.IniciarProcessamento(criadoEm.AddSeconds(1)).Sucesso.ShouldBeTrue();
            pedido.Finalizar(criadoEm.AddSeconds(6)).Sucesso.ShouldBeTrue();
            await sessaoDeBanco.Contexto.SaveChangesAsync();
        }

        using var resposta = await cliente.ObterAsync($"/orders/{criado.Id()}", sessao.AccessToken);

        var detalhe = await resposta.LerJsonAsync();
        detalhe.GetProperty("status").GetString().ShouldBe("Finalizado");
        var historico = detalhe.GetProperty("historico").EnumerateArray()
            .Select(linha => (
                Anterior: linha.GetProperty("status_anterior").GetString(),
                Novo: linha.GetProperty("status_novo").GetString(),
                Em: linha.GetProperty("ocorrido_em").GetDateTimeOffset()))
            .ToList();
        historico.ShouldBe(
        [
            (null, "Pendente", criadoEm),
            ("Pendente", "Processando", criadoEm.AddSeconds(1)),
            ("Processando", "Finalizado", criadoEm.AddSeconds(6)),
        ]);
    }

    [Fact]
    public async Task Pedido_que_nao_existe_devolve_404()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync($"/orders/{Guid.CreateVersion7()}", sessao.AccessToken);

        await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);
    }

    [Fact]
    public async Task Id_que_nao_e_uuid_devolve_404()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync("/orders/123", sessao.AccessToken);

        await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, "Recurso não encontrado.");
    }
}
