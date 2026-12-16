import { describe, expect, it } from 'vitest';

import { formatarMoeda } from './formatadores';

// O Intl separa o símbolo do número com espaço não separável (U+00A0), para o valor não quebrar de linha.
const NBSP = ' ';

describe('formatarMoeda', () => {
  it('usa ponto no milhar e vírgula nos centavos', () => {
    expect(formatarMoeda(1234.56)).toBe(`R$${NBSP}1.234,56`);
  });

  it('mostra sempre duas casas decimais', () => {
    expect(formatarMoeda(0)).toBe(`R$${NBSP}0,00`);
    expect(formatarMoeda(249.9)).toBe(`R$${NBSP}249,90`);
  });

  it('usa o sinal de menos tipográfico em valor negativo', () => {
    expect(formatarMoeda(-10)).toBe(`−R$${NBSP}10,00`);
  });
});
