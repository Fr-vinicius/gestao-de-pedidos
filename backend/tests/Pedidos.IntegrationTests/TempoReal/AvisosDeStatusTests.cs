using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Pedidos.Domain.Comum;
using Pedidos.Infrastructure.Mensageria;
using Pedidos.IntegrationTests.Suporte;
using RabbitMQ.Client.Exceptions;
using Shouldly;

namespace Pedidos.IntegrationTests.TempoReal;

/// <summary>
/// Da fila ao navegador, com Postgres e RabbitMQ de verdade: a OrderStatusChanged chega pela fila da
/// instância da API e sai pelo stream só para a conta dona do pedido.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class AvisosDeStatusTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(5);

    private static readonly string[] CamposDoEvento =
    [
        "event_type", "correlation_id", "versao", "pedido_id", "conta_id",
        "status_anterior", "status_novo", "ocorrido_em", "cliente_nome", "produto_nome",
    ];

    [Fact]
    public async Task Aviso_de_um_pedido_da_conta_A_chega_so_as_conexoes_da_conta_A()
    {
        await fabrica.EsperarFilaDaInstanciaAsync();
        using var cliente = fabrica.CreateClient();
        var contaA = Dados.NovaConta();
        var contaB = Dados.NovaConta();
        await using var daContaA = await StreamDeTeste.AbrirAsync(cliente, Token(contaA));
        await using var outraDaContaA = await StreamDeTeste.AbrirAsync(cliente, Token(contaA));
        await using var daContaB = await StreamDeTeste.AbrirAsync(cliente, Token(contaB));
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        var ocorridoEm = new DateTime(2026, 12, 17, 14, 32, 6, DateTimeKind.Utc).AddTicks(1_234_567);
        var avisoA = MensageriaExtensions.NovoAviso(contaA, ocorridoEm);
        var avisoB = MensageriaExtensions.NovoAviso(contaB);

        // Uma entrega de cada vez, na ordem da fila: quando o aviso de B chega a B, o de A já foi distribuído.
        await canal.PublicarAvisoAsync(avisoA);
        await canal.PublicarAvisoAsync(avisoB);
        await Esperar.AteAsync(
            "os avisos chegarem às três conexões",
            () => daContaA.Eventos.Count >= 1 && outraDaContaA.Eventos.Count >= 1 && daContaB.Eventos.Count >= 1);

        daContaB.Eventos.ShouldHaveSingleItem().Dados.GetProperty("pedido_id").GetGuid().ShouldBe(avisoB.PedidoId);
        foreach (var conexao in new[] { daContaA, outraDaContaA })
        {
            var evento = conexao.Eventos.ShouldHaveSingleItem();
            evento.Tipo.ShouldBe("status");
            evento.Dados.EnumerateObject().Select(campo => campo.Name).ShouldBe(CamposDoEvento);
            evento.Dados.GetProperty("pedido_id").GetGuid().ShouldBe(avisoA.PedidoId);
            evento.Dados.GetProperty("correlation_id").GetGuid().ShouldBe(avisoA.PedidoId);
            evento.Dados.GetProperty("conta_id").GetGuid().ShouldBe(contaA.Valor);
            evento.Dados.GetProperty("event_type").GetString().ShouldBe("OrderStatusChanged");
            evento.Dados.GetProperty("versao").GetInt32().ShouldBe(1);
            evento.Dados.GetProperty("ocorrido_em").GetString().ShouldBe("2026-12-17T14:32:06.123Z");
        }
    }

    [Fact]
    public async Task Aviso_sem_conta_com_conta_divergente_ou_ilegivel_e_descartado_com_log_e_nao_chega_a_ninguem()
    {
        await fabrica.EsperarFilaDaInstanciaAsync();
        using var cliente = fabrica.CreateClient();
        var contaA = Dados.NovaConta();
        var contaB = Dados.NovaConta();
        await using var daContaA = await StreamDeTeste.AbrirAsync(cliente, Token(contaA));
        await using var daContaB = await StreamDeTeste.AbrirAsync(cliente, Token(contaB));
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        var semConta = MensageriaExtensions.OrderStatusChanged(MensageriaExtensions.NovoAviso(contaA), contaNoHeader: null);
        var contaDivergente = MensageriaExtensions.OrderStatusChanged(MensageriaExtensions.NovoAviso(contaA), contaB.ToString());
        var (ilegivel, _) = MensageriaExtensions.OrderStatusChanged(MensageriaExtensions.NovoAviso(contaB), contaB.ToString());
        var valido = MensageriaExtensions.NovoAviso(contaA);

        await canal.PublicarAsync(Topologia.ExchangeDePedidos, Topologia.StatusAlterado, semConta.Propriedades, semConta.Corpo);
        await canal.PublicarAsync(Topologia.ExchangeDePedidos, Topologia.StatusAlterado, contaDivergente.Propriedades, contaDivergente.Corpo);
        await canal.PublicarAsync(Topologia.ExchangeDePedidos, Topologia.StatusAlterado, ilegivel, Encoding.UTF8.GetBytes("{\"pedido_id\":"));
        await canal.PublicarAvisoAsync(valido);
        await Esperar.AteAsync("o aviso válido chegar à conta A", () => daContaA.Eventos.Count == 1);

        daContaA.Eventos.Single().Dados.GetProperty("pedido_id").GetGuid().ShouldBe(valido.PedidoId);
        daContaB.Eventos.ShouldBeEmpty();
        foreach (var descartada in new[] { semConta.Propriedades, contaDivergente.Propriedades, ilegivel })
        {
            var messageId = descartada.MessageId.ShouldNotBeNull();
            fabrica.Logs.Linhas.Count(linha => linha.Contains(messageId) && linha.Contains("Descartado.")).ShouldBe(1);
        }
    }

    [Fact]
    public async Task Cada_instancia_da_API_recebe_o_mesmo_aviso_para_as_proprias_conexoes()
    {
        await using var segunda = fabrica.WithWebHostBuilder(_ => { });
        await fabrica.EsperarFilaDaInstanciaAsync();
        await segunda.EsperarFilaDaInstanciaAsync();
        using var clienteDaPrimeira = fabrica.CreateClient();
        using var clienteDaSegunda = segunda.CreateClient();
        var conta = Dados.NovaConta();
        await using var naPrimeira = await StreamDeTeste.AbrirAsync(clienteDaPrimeira, Token(conta));
        await using var naSegunda = await StreamDeTeste.AbrirAsync(clienteDaSegunda, Token(conta));
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        var aviso = MensageriaExtensions.NovoAviso(conta);

        await canal.PublicarAvisoAsync(aviso);

        await Esperar.AteAsync(
            "o aviso chegar pelas duas instâncias",
            () => naPrimeira.DoPedido(aviso.PedidoId).Count == 1 && naSegunda.DoPedido(aviso.PedidoId).Count == 1);
    }

    // De ponta a ponta: POST pela API, publicador do outbox na API, worker de teste e o stream da mesma conta.
    [Fact]
    public async Task Pedido_criado_pela_API_chega_ao_stream_como_Processando_e_depois_Finalizado()
    {
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        await canal.PrepararFilaDoWorkerAsync(banco);
        await using var api = fabrica.ComPublicador();
        await api.EsperarFilaDaInstanciaAsync();
        using var cliente = api.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var outraSessao = await cliente.AbrirSessaoAsync();
        await using var stream = await StreamDeTeste.AbrirAsync(cliente, sessao.AccessToken);
        await using var daOutraConta = await StreamDeTeste.AbrirAsync(cliente, outraSessao.AccessToken);

        var criado = await cliente.CriarPedidoEmTextoAsync(sessao, "Ana Lima", "Curso de SQL");
        var pedido = criado.Id();
        var relogio = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var worker = await WorkerDeTeste.IniciarAsync(banco, relogio);

        await Esperar.AteAsync(
            "os dois avisos do pedido no stream",
            () => stream.DoPedido(pedido).Count == 2,
            aCadaVolta: () => relogio.Advance(Espera));

        var eventos = stream.DoPedido(pedido);
        eventos.Select(evento => $"{evento.GetProperty("status_anterior").GetString()}>{evento.GetProperty("status_novo").GetString()}")
            .ShouldBe(["Pendente>Processando", "Processando>Finalizado"]);
        using var me = await cliente.ObterAsync("/auth/me", sessao.AccessToken);
        var conta = (await me.LerJsonAsync()).GetProperty("conta").GetProperty("id").GetGuid();
        using var detalhe = await cliente.ObterAsync($"{ApiDePedidosExtensions.Pedidos}/{pedido}", sessao.AccessToken);
        var historico = (await detalhe.LerJsonAsync()).GetProperty("historico").EnumerateArray().ToList();
        for (var i = 0; i < eventos.Count; i++)
        {
            eventos[i].EnumerateObject().Select(campo => campo.Name).ShouldBe(CamposDoEvento);
            eventos[i].GetProperty("event_type").GetString().ShouldBe("OrderStatusChanged");
            eventos[i].GetProperty("correlation_id").GetGuid().ShouldBe(pedido);
            eventos[i].GetProperty("conta_id").GetGuid().ShouldBe(conta);
            eventos[i].GetProperty("cliente_nome").GetString().ShouldBe("Ana Lima");
            eventos[i].GetProperty("produto_nome").GetString().ShouldBe("Curso de SQL");

            // A mesma data, no mesmo formato, que o histórico do pedido mostra.
            eventos[i].GetProperty("ocorrido_em").GetString().ShouldBe(historico[i + 1].GetProperty("ocorrido_em").GetString());
        }

        daOutraConta.DoPedido(pedido).ShouldBeEmpty();
    }

    // A fila da instância é exclusiva: some quando a conexão cai. A recuperação automática declara outra,
    // liga de novo e religa o consumidor, sem ninguém reiniciar a API.
    [Fact]
    public async Task Com_o_RabbitMQ_parado_e_iniciado_de_novo_o_consumo_volta_sozinho()
    {
        await using var broker = BancoFixture.CriarBroker(PortaLivre());
        await broker.StartAsync();
        var opcoes = BancoFixture.BrokerDe(broker);
        await using var api = fabrica.WithWebHostBuilder(builder =>
        {
            foreach (var (chave, valor) in BancoFixture.ConfiguracaoDo(opcoes))
            {
                builder.UseSetting(chave, valor);
            }
        });
        await api.EsperarFilaDaInstanciaAsync();
        var consumidor = api.Services.GetRequiredService<ConsumidorDeStatus>();
        using var cliente = api.CreateClient();
        var conta = Dados.NovaConta();
        await using var stream = await StreamDeTeste.AbrirAsync(cliente, Token(conta));

        await broker.StopAsync();
        await Esperar.AteAsync("o consumo parar com o broker", () => !consumidor.Consumindo);
        await broker.StartAsync();

        await using var canal = await CanalDeTeste.AbrirAsync(opcoes);
        var aviso = MensageriaExtensions.NovoAviso(conta);
        await Esperar.AteAsync("a fila da instância ligada de novo", async () =>
        {
            try
            {
                // Publicação obrigatória: sem nenhuma fila ligada, o broker devolve o aviso.
                await canal.PublicarAvisoAsync(aviso);
                return true;
            }
            catch (PublishException)
            {
                return false;
            }
        });

        await Esperar.AteAsync("o aviso chegar ao stream aberto antes da queda", () => stream.DoPedido(aviso.PedidoId).Count == 1);
        consumidor.Consumindo.ShouldBeTrue();
    }

    private static string Token(ContaId conta) =>
        TokenDeTeste.Emitir(Guid.CreateVersion7(), conta.Valor, DateTime.UtcNow.AddMinutes(15));

    private static int PortaLivre()
    {
        using var ouvinte = new TcpListener(IPAddress.Loopback, 0);
        ouvinte.Start();
        return ((IPEndPoint)ouvinte.LocalEndpoint).Port;
    }
}
