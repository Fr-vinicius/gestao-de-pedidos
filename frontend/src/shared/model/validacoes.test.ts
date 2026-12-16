import { describe, expect, it } from 'vitest';
import type { z } from 'zod';

import { email, nome, senhaDeEntrada, senhaNova } from './validacoes';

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
});
