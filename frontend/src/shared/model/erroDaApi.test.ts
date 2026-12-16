import { describe, expect, it } from 'vitest';

import { ErroDaApi, textoDoErro } from './erroDaApi';

describe('ErroDaApi', () => {
  it('comErros troca só os erros por campo', () => {
    const original = new ErroDaApi({
      status: 409,
      titulo: 'E-mail já cadastrado.',
      codigo: 'usuario.email_ja_cadastrado',
      traceId: '00-abc-01',
    });

    const copia = original.comErros({ email: ['E-mail já cadastrado.'] });

    expect(copia).toMatchObject({
      status: 409,
      titulo: 'E-mail já cadastrado.',
      codigo: 'usuario.email_ja_cadastrado',
      traceId: '00-abc-01',
      erros: { email: ['E-mail já cadastrado.'] },
    });
    expect(original.erros).toEqual({});
  });
});

describe('textoDoErro', () => {
  it('usa o título que veio da API', () => {
    expect(textoDoErro(new ErroDaApi({ status: 401, titulo: 'E-mail ou senha incorretos.' }))).toBe(
      'E-mail ou senha incorretos.',
    );
  });

  it('acrescenta o tempo de espera do Retry-After', () => {
    const limite = 'Muitas requisições. Aguardar antes de tentar novamente.';

    expect(textoDoErro(new ErroDaApi({ status: 429, titulo: limite, esperarSegundos: 42 }))).toBe(
      `${limite} Tempo de espera: 42 segundos.`,
    );
    expect(textoDoErro(new ErroDaApi({ status: 429, titulo: limite, esperarSegundos: 1 }))).toBe(
      `${limite} Tempo de espera: 1 segundo.`,
    );
  });

  it('falha que não veio da API vira o erro inesperado', () => {
    expect(textoDoErro(new TypeError('x'))).toBe('Erro inesperado. Tentar novamente em instantes.');
  });
});
