import { describe, expect, it } from 'vitest';
import { z } from 'zod';

import {
  dinheiroPositivo,
  email,
  exigirValor,
  nome,
  senhaDeEntrada,
  senhaNova,
} from './validacoes';

function primeiraMensagem(esquema: z.ZodType, valor: unknown): string | undefined {
  const resultado = esquema.safeParse(valor);
  return resultado.success ? undefined : resultado.error.issues[0]?.message;
}

describe('validacoes', () => {
  it('nome: obrigatório, sem espaços nas pontas e até 120 caracteres', () => {
    expect(primeiraMensagem(nome, '')).toBe('Campo obrigatório.');
    expect(primeiraMensagem(nome, '   ')).toBe('Campo obrigatório.');
    expect(primeiraMensagem(nome, 'a'.repeat(121))).toBe('Use no máximo 120 caracteres.');
    expect(nome.parse('  Loja da Maria  ')).toBe('Loja da Maria');
    expect(primeiraMensagem(nome, 'a'.repeat(120))).toBeUndefined();
  });

  it('e-mail: obrigatório e com o formato do domínio', () => {
    const invalido = 'E-mail inválido. Use o formato nome@dominio.com.';
    expect(primeiraMensagem(email, '')).toBe('Campo obrigatório.');
    expect(primeiraMensagem(email, 'maria')).toBe(invalido);
    expect(primeiraMensagem(email, '@exemplo.com')).toBe(invalido);
    expect(primeiraMensagem(email, 'maria@@exemplo.com')).toBe(invalido);
    expect(primeiraMensagem(email, 'maria@exemplo')).toBe(invalido);
    expect(primeiraMensagem(email, 'maria@exemplo.')).toBe(invalido);
    expect(primeiraMensagem(email, 'maria@exemplo..com')).toBe(invalido);
    expect(primeiraMensagem(email, 'ma ria@exemplo.com')).toBe(invalido);
    expect(email.parse(' maria@exemplo.com ')).toBe('maria@exemplo.com');
  });

  it('senha nova: de 8 a 128 caracteres, sem cortar espaços', () => {
    const tamanho = 'Senha deve ter de 8 a 128 caracteres.';
    expect(primeiraMensagem(senhaNova, '')).toBe('Campo obrigatório.');
    expect(primeiraMensagem(senhaNova, '1234567')).toBe(tamanho);
    expect(primeiraMensagem(senhaNova, 'a'.repeat(129))).toBe(tamanho);
    expect(senhaNova.parse(' 1234567')).toBe(' 1234567');
  });

  it('senha de entrada: só obrigatória', () => {
    expect(primeiraMensagem(senhaDeEntrada, '')).toBe('Campo obrigatório.');
    expect(primeiraMensagem(senhaDeEntrada, '1')).toBeUndefined();
  });

  it('dinheiro: maior que zero, até duas casas sem arredondar e até o limite do banco', () => {
    expect(primeiraMensagem(dinheiroPositivo, 0)).toBe('Valor deve ser maior que zero.');
    expect(primeiraMensagem(dinheiroPositivo, -10)).toBe('Valor deve ser maior que zero.');
    expect(primeiraMensagem(dinheiroPositivo, 12.345)).toBe('Use no máximo duas casas decimais.');
    expect(primeiraMensagem(dinheiroPositivo, 10_000_000_000)).toBe(
      'Valor acima do limite de R$ 9.999.999.999,99.',
    );
    expect(primeiraMensagem(dinheiroPositivo, undefined)).toBe('Campo obrigatório.');
    expect(dinheiroPositivo.parse(249.9)).toBe(249.9);
    expect(dinheiroPositivo.parse(0.1 + 0.2)).toBeCloseTo(0.3);
    expect(dinheiroPositivo.parse(9_999_999_999.99)).toBe(9_999_999_999.99);
  });

  it('exigirValor: nulo é campo obrigatório, e o resto segue para o próximo esquema', () => {
    const valor = z.number().nullable().transform(exigirValor).pipe(dinheiroPositivo);

    expect(primeiraMensagem(valor, null)).toBe('Campo obrigatório.');
    expect(primeiraMensagem(valor, 0)).toBe('Valor deve ser maior que zero.');
    expect(valor.parse(10)).toBe(10);
  });
});
