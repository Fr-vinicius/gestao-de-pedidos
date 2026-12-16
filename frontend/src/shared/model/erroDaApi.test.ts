import { describe, expect, it } from 'vitest';

import { ehNaoEncontrado, ErroDaApi, falhaDoFormulario, textoDoErro } from './erroDaApi';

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

describe('falhaDoFormulario', () => {
  const CAMPOS = ['nome', 'email'] as const;

  it('cada erro de validação vai para o campo de mesmo nome, com a primeira mensagem', () => {
    const erro = new ErroDaApi({
      status: 400,
      titulo: 'Dados inválidos.',
      erros: {
        nome: ['Campo obrigatório.', 'Outra.'],
        email: ['E-mail inválido. Use o formato nome@dominio.com.'],
        senha: ['Campo que o formulário não tem.'],
      },
    });

    expect(falhaDoFormulario(erro, CAMPOS)).toEqual({
      erros: {
        nome: 'Campo obrigatório.',
        email: 'E-mail inválido. Use o formato nome@dominio.com.',
      },
      geral: null,
    });
  });

  it('sem erro de campo conhecido, o texto do erro é o geral', () => {
    const conflito = new ErroDaApi({
      status: 409,
      titulo:
        'Requisição com esta Idempotency-Key ainda em andamento. Aguardar e tentar novamente.',
      erros: { outro: ['x'] },
    });

    expect(falhaDoFormulario(conflito, CAMPOS)).toEqual({
      erros: {},
      geral: 'Requisição com esta Idempotency-Key ainda em andamento. Aguardar e tentar novamente.',
    });
    expect(falhaDoFormulario(new TypeError('x'), CAMPOS).geral).toBe(
      'Erro inesperado. Tentar novamente em instantes.',
    );
  });
});

describe('ehNaoEncontrado', () => {
  it('só o 404 da API', () => {
    expect(ehNaoEncontrado(new ErroDaApi({ status: 404, titulo: 'Cliente não encontrado.' }))).toBe(
      true,
    );
    expect(ehNaoEncontrado(new ErroDaApi({ status: 409, titulo: 'x' }))).toBe(false);
    expect(ehNaoEncontrado(new Error('404'))).toBe(false);
  });
});
