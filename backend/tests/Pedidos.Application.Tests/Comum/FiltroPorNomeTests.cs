using Pedidos.Application.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Comum;

public sealed class FiltroPorNomeTests
{
    [Fact]
    public void Os_dois_textos_ficam_sem_espacos_nas_pontas_e_em_minusculas()
    {
        var filtro = FiltroPorNome.De("  SOUza ", " Maria SOUZA  ");

        filtro.Trecho.ShouldBe("souza");
        filtro.NomeExato.ShouldBe("maria souza");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Texto_em_branco_e_filtro_ausente(string? texto)
    {
        var filtro = FiltroPorNome.De(texto, texto);

        filtro.Trecho.ShouldBeNull();
        filtro.NomeExato.ShouldBeNull();
    }
}
