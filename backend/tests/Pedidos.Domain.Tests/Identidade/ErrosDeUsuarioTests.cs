using Pedidos.Domain.Identidade;
using Shouldly;

namespace Pedidos.Domain.Tests.Identidade;

/// <summary>As mensagens do login são contrato (docs/API.md, "Login seguro"): a tela as mostra como chegam.</summary>
public sealed class ErrosDeUsuarioTests
{
    [Fact]
    public void Recusa_do_login_nao_diz_o_que_errou_e_avisa_do_bloqueio_com_os_numeros_da_regra_do_usuario()
    {
        ErrosDeUsuario.CredenciaisInvalidas.Mensagem.ShouldBe(
            "E-mail ou senha incorretos. Após 5 tentativas erradas, o acesso fica bloqueado por 15 minutos.");
    }
}
