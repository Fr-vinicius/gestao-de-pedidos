using Pedidos.Application.Analises;
using Pedidos.Application.Analises.ObterStatusDasPerguntas;
using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Analises.Suporte;
using Pedidos.Application.Tests.Suporte;
using Pedidos.Domain.Comum;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.Application.Tests.Analises;

public sealed class ObterStatusDasPerguntasHandlerTests
{
    private readonly SessaoFalsa _sessao = new() { ContaId = new ContaId(Guid.CreateVersion7()) };

    [Fact]
    public void Com_o_provedor_configurado_o_modulo_esta_ativo()
    {
        var modelo = new ModeloDeRoteiro();

        var resultado = Obter(modelo);

        resultado.Valor.Ativo.ShouldBeTrue();
        modelo.Conversas.ShouldBeEmpty();
    }

    [Fact]
    public void Sem_a_chave_do_provedor_o_modulo_esta_desligado()
    {
        var resultado = Obter(new ModeloDesligado());

        resultado.Valor.Ativo.ShouldBeFalse();
    }

    [Fact]
    public void Sem_conta_na_sessao_e_sessao_invalida()
    {
        _sessao.ContaId = null;

        var resultado = Obter(new ModeloDeRoteiro());

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
    }

    private Resultado<StatusDasPerguntas> Obter(IModeloDeLinguagem modelo) =>
        new ObterStatusDasPerguntasHandler(_sessao, modelo).Executar();
}
