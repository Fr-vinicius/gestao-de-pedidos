using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;
using Pedidos.Infrastructure.Persistencia;
using Pedidos.IntegrationTests.Suporte;
using Pedidos.Migrator;
using Shouldly;

namespace Pedidos.IntegrationTests.Identidade;

[Collection(ColecaoDeBanco.Nome)]
public sealed class ContasDeDemonstracaoTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string Senha1 = "demonstracao-de-teste-1";
    private const string Senha2 = "demonstracao-de-teste-2";

    private readonly string _email1 = ApiDeIdentidadeExtensions.NovoEmail();
    private readonly string _email2 = ApiDeIdentidadeExtensions.NovoEmail();

    private async Task<Resultado<int>> SemearAsync(params (string Chave, string? Valor)[] variaveis)
    {
        var configuracao = new ConfigurationBuilder()
            .AddInMemoryCollection(variaveis.ToDictionary(variavel => $"Seed:{variavel.Chave}", variavel => variavel.Valor))
            .Build();

        // Como o Migrator: com o usuário dono das tabelas e sem conta na sessão.
        await using var contexto = PedidosDbContextFactory.Criar(banco.ConexaoDoDono);
        return await ContasDeDemonstracao.CriarAsync(contexto, configuracao, TimeProvider.System);
    }

    private Task<Resultado<int>> SemearAsDuasAsync() => SemearAsync(
        ("Demo", "true"),
        ("Email1", _email1),
        ("Senha1", Senha1),
        ("Email2", _email2),
        ("Senha2", Senha2));

    private async Task<long> ContarUsuariosAsync()
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        return await conexao.UmAsync<long>(
            "select count(*) from identidade.usuarios where email in (@email1, @email2)",
            ("email1", _email1),
            ("email2", _email2));
    }

    [Fact]
    public async Task Seed_cria_duas_contas_com_um_usuario_cada_e_as_duas_entram_pela_api()
    {
        var resultado = await SemearAsDuasAsync();

        resultado.Valor.ShouldBe(2);

        await using var contexto = PedidosDbContextFactory.Criar(banco.ConexaoDoDono);
        var usuarios = await contexto.Usuarios
            .Where(usuario => usuario.Email == Email.Criar(_email1).Valor || usuario.Email == Email.Criar(_email2).Valor)
            .ToListAsync();
        usuarios.Count.ShouldBe(2);
        usuarios.Select(usuario => usuario.ContaId).Distinct().Count().ShouldBe(2);
        usuarios.ShouldAllBe(usuario => usuario.SenhaHash != Senha1 && usuario.SenhaHash != Senha2);

        using var cliente = fabrica.CreateClient();
        using var primeira = await cliente.EntrarAsync(_email1, Senha1);
        using var segunda = await cliente.EntrarAsync(_email2, Senha2);
        using var trocada = await cliente.EntrarAsync(_email1, Senha2);

        primeira.StatusCode.ShouldBe(HttpStatusCode.OK);
        segunda.StatusCode.ShouldBe(HttpStatusCode.OK);
        trocada.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Seed_repetido_nao_duplica_nem_altera_as_contas()
    {
        await SemearAsDuasAsync();

        var repetido = await SemearAsDuasAsync();

        repetido.Valor.ShouldBe(0);
        (await ContarUsuariosAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task Seed_desligado_nao_cria_nada()
    {
        var resultado = await SemearAsync(
            ("Demo", "false"),
            ("Email1", _email1),
            ("Senha1", Senha1),
            ("Email2", _email2),
            ("Senha2", Senha2));

        resultado.Valor.ShouldBe(0);
        (await ContarUsuariosAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Seed_sem_as_variaveis_nao_cria_nada_e_nao_falha()
    {
        var semNenhuma = await SemearAsync();
        var soLigado = await SemearAsync(("Demo", "true"), ("Email1", ""), ("Senha1", ""));

        semNenhuma.Valor.ShouldBe(0);
        soLigado.Valor.ShouldBe(0);
    }

    [Fact]
    public async Task Seed_com_senha_fora_da_regra_falha_e_nao_cria_nada()
    {
        var resultado = await SemearAsync(("Demo", "true"), ("Email1", _email1), ("Senha1", "curta"));

        resultado.Erro.ShouldBe(ErrosDeSenha.TamanhoInvalido);
        (await ContarUsuariosAsync()).ShouldBe(0);
    }
}
