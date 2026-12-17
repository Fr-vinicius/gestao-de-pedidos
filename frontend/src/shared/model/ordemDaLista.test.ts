import { describe, expect, it } from 'vitest';

import {
  ehOrdemPadrao,
  type OrdemDaLista,
  type OrdenacaoDaLista,
  ordemDaUrl,
  proximaOrdemDaLista,
  textoDaOrdem,
} from './ordemDaLista';

const ORDENACAO: OrdenacaoDaLista<'nome' | 'data'> = {
  campos: ['nome', 'data'],
  padrao: { campo: 'nome', direcao: 'asc' },
  direcaoInicial: { nome: 'asc', data: 'desc' },
};

describe('ordem da lista na URL', () => {
  it('lê campo e direção da lista fechada', () => {
    expect(ordemDaUrl('data:asc', ORDENACAO)).toEqual({ campo: 'data', direcao: 'asc' });
  });

  it('texto que não vale volta ao padrão', () => {
    for (const texto of [null, '', 'data', 'data:DESC', 'id:asc', 'nome:asc:desc']) {
      expect(ordemDaUrl(texto, ORDENACAO)).toEqual(ORDENACAO.padrao);
    }
  });

  it('escreve com o nome da tela ou com o nome da API', () => {
    const ordem: OrdemDaLista<'nome' | 'data'> = { campo: 'data', direcao: 'desc' };

    expect(textoDaOrdem(ordem)).toBe('data:desc');
    expect(textoDaOrdem(ordem, { nome: 'nome', data: 'criado_em' })).toBe('criado_em:desc');
    expect(ehOrdemPadrao(ordem, ORDENACAO)).toBe(false);
    expect(ehOrdemPadrao(ORDENACAO.padrao, ORDENACAO)).toBe(true);
  });

  it('a mesma coluna inverte a direção; coluna nova começa na direção dela', () => {
    const porNome = ORDENACAO.padrao;

    expect(proximaOrdemDaLista(porNome, 'nome', ORDENACAO)).toEqual({
      campo: 'nome',
      direcao: 'desc',
    });
    expect(proximaOrdemDaLista(porNome, 'data', ORDENACAO)).toEqual({
      campo: 'data',
      direcao: 'desc',
    });
  });
});
