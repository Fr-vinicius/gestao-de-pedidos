import { describe, expect, it } from 'vitest';

import {
  FILTRO_DA_LISTA_PADRAO,
  filtroDaListaDaUrl,
  parametrosDaLista,
  ultimaPagina,
} from './filtroDaLista';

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

  it('a última página com item; uma página só quando a lista está vazia', () => {
    expect(ultimaPagina(41, 20)).toBe(3);
    expect(ultimaPagina(40, 20)).toBe(2);
    expect(ultimaPagina(0, 20)).toBe(1);
  });
});
