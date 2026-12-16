using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;
using Pedidos.Domain.Tests.Suporte;
using Shouldly;

namespace Pedidos.Domain.Tests.Identidade;

public sealed class RefreshTokenTests
{
    private static readonly UsuarioId Usuario = new(Guid.Parse("0193f6a1-0000-7000-8000-000000000001"));
    private static readonly Guid Familia = Guid.Parse("0193f6a5-0000-7000-8000-00000000000f");
    private static readonly Guid PrimeiroId = Guid.Parse("0193f6a5-0000-7000-8000-000000000001");
    private static readonly Guid SegundoId = Guid.Parse("0193f6a5-0000-7000-8000-000000000002");

    private static RefreshToken TokenEmitido() =>
        RefreshToken.Emitir(PrimeiroId, Usuario, Familia, "hash-1", Dados.Agora);

    [Fact]
    public void Token_emitido_vale_por_sete_dias()
    {
        var token = TokenEmitido();

        token.ExpiraEm.ShouldBe(Dados.Agora.AddDays(7));
        token.EstaAtivo(Dados.Agora.AddDays(7).AddSeconds(-1)).ShouldBeTrue();
        token.EstaAtivo(Dados.Agora.AddDays(7)).ShouldBeFalse();
    }

    [Fact]
    public void Renovar_marca_o_uso_e_devolve_o_sucessor_na_mesma_familia()
    {
        var token = TokenEmitido();
        var naRenovacao = Dados.Agora.AddHours(1);

        var sucessor = token.Renovar(SegundoId, "hash-2", naRenovacao).Valor;

        token.JaFoiUsado.ShouldBeTrue();
        token.UsadoEm.ShouldBe(naRenovacao);
        token.EstaAtivo(naRenovacao).ShouldBeFalse();
        sucessor.Id.ShouldBe(SegundoId);
        sucessor.FamiliaId.ShouldBe(Familia);
        sucessor.UsuarioId.ShouldBe(Usuario);
        sucessor.TokenHash.ShouldBe("hash-2");
        sucessor.ExpiraEm.ShouldBe(naRenovacao.AddDays(7));
        sucessor.EstaAtivo(naRenovacao).ShouldBeTrue();
    }

    [Fact]
    public void Token_ja_usado_nao_renova_de_novo()
    {
        var token = TokenEmitido();
        token.Renovar(SegundoId, "hash-2", Dados.Agora.AddHours(1));

        var segundaTentativa = token.Renovar(Guid.Parse("0193f6a5-0000-7000-8000-000000000003"), "hash-3", Dados.Agora.AddHours(2));

        segundaTentativa.Erro.ShouldBe(ErrosDeRefreshToken.Inativo);
    }

    [Fact]
    public void Token_expirado_nao_renova()
    {
        var token = TokenEmitido();

        token.Renovar(SegundoId, "hash-2", Dados.Agora.AddDays(8)).Erro.ShouldBe(ErrosDeRefreshToken.Inativo);
        token.JaFoiUsado.ShouldBeFalse();
    }

    [Fact]
    public void Token_revogado_nao_renova()
    {
        var token = TokenEmitido();
        token.Revogar(Dados.Agora.AddMinutes(5));

        token.EstaAtivo(Dados.Agora.AddMinutes(6)).ShouldBeFalse();
        token.Renovar(SegundoId, "hash-2", Dados.Agora.AddMinutes(6)).Erro.ShouldBe(ErrosDeRefreshToken.Inativo);
    }

    [Fact]
    public void Revogar_duas_vezes_mantem_a_data_da_primeira()
    {
        var token = TokenEmitido();

        token.Revogar(Dados.Agora.AddMinutes(5));
        token.Revogar(Dados.Agora.AddMinutes(50));

        token.RevogadoEm.ShouldBe(Dados.Agora.AddMinutes(5));
    }
}
