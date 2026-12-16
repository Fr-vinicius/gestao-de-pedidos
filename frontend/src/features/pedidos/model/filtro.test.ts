import { describe, expect, it } from 'vitest';

import { FILTRO_PADRAO, filtroDaUrl, parametrosDoFiltro, proximaOrdem, temFiltro } from './filtro';

describe('filtro da lista na URL', () => {
  it('lê status, busca, ordem, página e tamanho', () => {
    const filtro = filtroDaUrl(
      new URLSearchParams('status=Processando&busca=+maria+&ordem=valor:asc&pagina=3&tamanho=50'),
    );

    expect(filtro).toEqual({
      status: 'Processando',
      busca: 'maria',
      ordem: { campo: 'valor', direcao: 'asc' },
      pagina: 3,
      tamanho: 50,
    });
  });

  it('valor que não vale volta ao padrão', () => {
    const filtro = filtroDaUrl(
      new URLSearchParams('status=pendente&ordem=status:asc&pagina=0&tamanho=101'),
    );

    expect(filtro).toEqual(FILTRO_PADRAO);
    expect(filtroDaUrl(new URLSearchParams('pagina=abc&ordem=valor:cima'))).toEqual(FILTRO_PADRAO);
  });

  it('escreve só o que difere do padrão, e lê de volta o mesmo filtro', () => {
    expect(parametrosDoFiltro(FILTRO_PADRAO).toString()).toBe('');

    const filtro = { ...FILTRO_PADRAO, status: 'Finalizado' as const, pagina: 2, busca: 'curso' };
    const parametros = parametrosDoFiltro(filtro);

    expect(parametros.toString()).toBe('status=Finalizado&busca=curso&pagina=2');
    expect(filtroDaUrl(parametros)).toEqual(filtro);
  });

  it('a mesma coluna inverte a direção; coluna nova começa de A a Z no texto e do maior no número', () => {
    const porData = FILTRO_PADRAO.ordem;

    expect(proximaOrdem(porData, 'data')).toEqual({ campo: 'data', direcao: 'asc' });
    expect(proximaOrdem(porData, 'cliente')).toEqual({ campo: 'cliente', direcao: 'asc' });
    expect(proximaOrdem(porData, 'valor')).toEqual({ campo: 'valor', direcao: 'desc' });
  });

  it('status ou busca contam como filtro; ordem e página, não', () => {
    expect(temFiltro(FILTRO_PADRAO)).toBe(false);
    expect(temFiltro({ ...FILTRO_PADRAO, pagina: 3 })).toBe(false);
    expect(temFiltro({ ...FILTRO_PADRAO, busca: 'x' })).toBe(true);
    expect(temFiltro({ ...FILTRO_PADRAO, status: 'Pendente' })).toBe(true);
  });
});
