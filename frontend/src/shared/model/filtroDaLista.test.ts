import { describe, expect, it } from 'vitest';

import {
  FILTRO_DA_LISTA_PADRAO,
  filtroDaListaDaUrl,
  filtroOrdenadoDaUrl,
  parametrosDaLista,
  parametrosDaListaOrdenada,
  ultimaPagina,
} from './filtroDaLista';
import type { OrdenacaoDaLista } from './ordemDaLista';

const ORDENACAO: OrdenacaoDaLista<'nome' | 'preco'> = {
  campos: ['nome', 'preco'],
  padrao: { campo: 'nome', direcao: 'asc' },
  direcaoInicial: { nome: 'asc', preco: 'desc' },
};

describe('filtro da lista na URL', () => {
  it('lê busca, página e tamanho', () => {
    expect(filtroDaListaDaUrl(new URLSearchParams('busca=+maria+&pagina=3&tamanho=50'))).toEqual({
      busca: 'maria',
      pagina: 3,
      tamanho: 50,
    });
  });

  it('valor fora da faixa da API volta ao padrão', () => {
    expect(filtroDaListaDaUrl(new URLSearchParams('pagina=0&tamanho=101'))).toEqual(
      FILTRO_DA_LISTA_PADRAO,
    );
    expect(filtroDaListaDaUrl(new URLSearchParams('pagina=abc&tamanho=-1'))).toEqual(
      FILTRO_DA_LISTA_PADRAO,
    );
  });

  it('escreve só o que difere do padrão, e lê de volta o mesmo filtro', () => {
    expect(parametrosDaLista(FILTRO_DA_LISTA_PADRAO).toString()).toBe('');

    const filtro = { ...FILTRO_DA_LISTA_PADRAO, busca: 'curso', pagina: 2 };
    const parametros = parametrosDaLista(filtro);

    expect(parametros.toString()).toBe('busca=curso&pagina=2');
    expect(filtroDaListaDaUrl(parametros)).toEqual(filtro);
  });

  it('com ordem: escreve a ordem só fora do padrão, e lê de volta o mesmo filtro', () => {
    const padrao = filtroOrdenadoDaUrl(new URLSearchParams(), ORDENACAO);
    expect(padrao).toEqual({ ...FILTRO_DA_LISTA_PADRAO, ordem: ORDENACAO.padrao });
    expect(parametrosDaListaOrdenada(padrao, ORDENACAO).toString()).toBe('');

    const filtro = {
      ...padrao,
      busca: 'curso',
      pagina: 2,
      ordem: { campo: 'preco', direcao: 'asc' } as const,
    };
    const parametros = parametrosDaListaOrdenada(filtro, ORDENACAO);

    expect(parametros.toString()).toBe('busca=curso&ordem=preco%3Aasc&pagina=2');
    expect(filtroOrdenadoDaUrl(parametros, ORDENACAO)).toEqual(filtro);
    expect(filtroOrdenadoDaUrl(new URLSearchParams('ordem=valor:asc'), ORDENACAO).ordem).toEqual(
      ORDENACAO.padrao,
    );
  });

  it('a última página com item; uma página só quando a lista está vazia', () => {
    expect(ultimaPagina(41, 20)).toBe(3);
    expect(ultimaPagina(40, 20)).toBe(2);
    expect(ultimaPagina(0, 20)).toBe(1);
  });
});
