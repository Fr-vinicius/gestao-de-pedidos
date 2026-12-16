import { describe, expect, it } from 'vitest';

import { interpretarDinheiro, valorDosDigitos } from './dinheiro';

describe('valorDosDigitos', () => {
  it('lê o que foi digitado como centavos', () => {
    expect(valorDosDigitos('24990')).toBe(249.9);
    expect(valorDosDigitos('249,905')).toBe(2499.05);
    expect(valorDosDigitos('0')).toBe(0);
    expect(valorDosDigitos('0,005')).toBe(0.05);
  });

  it('sem dígito é nulo, e além de 12 dígitos é recusado', () => {
    expect(valorDosDigitos('')).toBeNull();
    expect(valorDosDigitos('R$ ')).toBeNull();
    expect(valorDosDigitos('999999999999')).toBe(9_999_999_999.99);
    expect(valorDosDigitos('9999999999999')).toBeUndefined();
  });
});

describe('interpretarDinheiro', () => {
  it('lê pt-BR, ponto decimal e o símbolo da moeda', () => {
    expect(interpretarDinheiro('1.234,56')).toBe(1234.56);
    expect(interpretarDinheiro('1234,56')).toBe(1234.56);
    expect(interpretarDinheiro('1234.56')).toBe(1234.56);
    expect(interpretarDinheiro('1,234.56')).toBe(1234.56);
    expect(interpretarDinheiro('R$ 249,90')).toBe(249.9);
    expect(interpretarDinheiro('1.234')).toBe(1234);
  });

  it('mantém casas demais e o sinal, para a validação recusar', () => {
    expect(interpretarDinheiro('12,345')).toBe(12.345);
    expect(interpretarDinheiro('-10,00')).toBe(-10);
  });

  it('texto que não é valor é nulo', () => {
    expect(interpretarDinheiro('abc')).toBeNull();
    expect(interpretarDinheiro('12,3,4')).toBeNull();
    expect(interpretarDinheiro('')).toBeNull();
  });
});
