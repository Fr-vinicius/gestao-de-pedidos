using Pedidos.Application.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Comum;

public sealed class PaginacaoTests
{
    [Fact]
    public void Sem_pagina_e_sem_tamanho_e_a_primeira_pagina_com_o_tamanho_maximo()
    {
        var paginacao = Paginacao.Criar(pagina: null, tamanho: null).Valor;

        paginacao.Pagina.ShouldBe(1);
        paginacao.Tamanho.ShouldBe(100);
        paginacao.Pular.ShouldBe(0);
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(1, 100, 0)]
    [InlineData(3, 20, 40)]
    [InlineData(100_000, 100, 9_999_900)]
    public void Pagina_e_tamanho_dentro_da_faixa_sao_aceitos(int pagina, int tamanho, int pular)
    {
        var paginacao = Paginacao.Criar(pagina, tamanho).Valor;

        paginacao.Pagina.ShouldBe(pagina);
        paginacao.Tamanho.ShouldBe(tamanho);
        paginacao.Pular.ShouldBe(pular);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100_001)]
    [InlineData(int.MaxValue)]
    public void Pagina_fora_da_faixa_e_recusada(int pagina)
    {
        Paginacao.Criar(pagina, tamanho: null).Erro.ShouldBe(ErrosDePaginacao.PaginaInvalida);
        Paginacao.ValidarPagina(pagina).Erro.ShouldBe(ErrosDePaginacao.PaginaInvalida);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(int.MaxValue)]
    public void Tamanho_fora_da_faixa_e_recusado_sem_ser_cortado_no_teto(int tamanho)
    {
        Paginacao.Criar(pagina: null, tamanho).Erro.ShouldBe(ErrosDePaginacao.TamanhoInvalido);
        Paginacao.ValidarTamanho(tamanho).Erro.ShouldBe(ErrosDePaginacao.TamanhoInvalido);
    }

    [Fact]
    public void Valor_ausente_e_valido_nas_duas_conferencias()
    {
        Paginacao.ValidarPagina(null).Sucesso.ShouldBeTrue();
        Paginacao.ValidarTamanho(null).Sucesso.ShouldBeTrue();
    }

    [Fact]
    public void Duas_paginacoes_iguais_sao_a_mesma()
    {
        Paginacao.Criar(2, 10).Valor.ShouldBe(Paginacao.Criar(2, 10).Valor);
    }
}
