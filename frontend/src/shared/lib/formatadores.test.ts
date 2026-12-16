import { describe, expect, it } from 'vitest';

import {
  formatarData,
  formatarDataComSegundos,
  formatarDataRelativa,
  formatarDecimal,
  formatarMoeda,
  formatarNumero,
} from './formatadores';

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

describe('formatarNumero e formatarDecimal', () => {
  it('inteiro com ponto no milhar', () => {
    expect(formatarNumero(4870)).toBe('4.870');
    expect(formatarNumero(0)).toBe('0');
  });

  it('decimal com duas casas, sem o símbolo da moeda', () => {
    expect(formatarDecimal(1234.56)).toBe('1.234,56');
    expect(formatarDecimal(249.9)).toBe('249,90');
    expect(formatarDecimal(12.345)).toBe('12,345');
  });
});

// As datas são montadas no fuso local, o mesmo que o formatador usa: o teste vale em qualquer fuso.
describe('datas', () => {
  const venda = new Date(2026, 11, 17, 14, 32, 5);

  it('data e hora curtas, sem vírgula', () => {
    expect(formatarData(venda)).toBe('17/12/26 14:32');
    expect(formatarDataComSegundos(venda)).toBe('17/12/26 14:32:05');
    expect(formatarData(new Date(2026, 0, 3, 4, 5))).toBe('03/01/26 04:05');
  });

  it('relativa quando é de hoje', () => {
    expect(formatarDataRelativa(venda, new Date(2026, 11, 17, 14, 32, 40))).toBe('agora');
    expect(formatarDataRelativa(venda, new Date(2026, 11, 17, 14, 35, 10))).toBe('há 3 min');
    expect(formatarDataRelativa(venda, new Date(2026, 11, 17, 16, 40))).toBe('há 2 h');
  });

  it('data completa em outro dia ou no futuro', () => {
    expect(formatarDataRelativa(venda, new Date(2026, 11, 18, 0, 5))).toBe('17/12/26 14:32');
    expect(formatarDataRelativa(venda, new Date(2026, 11, 17, 14, 0))).toBe('17/12/26 14:32');
  });
});
