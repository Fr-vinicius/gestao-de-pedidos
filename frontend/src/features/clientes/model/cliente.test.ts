import { describe, expect, it } from 'vitest';

import { clienteSchema, formularioDoCliente } from './cliente';

function erros(valores: { nome: string; email: string }) {
  const resultado = clienteSchema.safeParse(valores);
  return resultado.success
    ? {}
    : Object.fromEntries(resultado.error.issues.map((erro) => [erro.path[0], erro.message]));
}

describe('cliente', () => {
  it('nome obrigatório e até 120 caracteres, com as mensagens do backend', () => {
    expect(erros({ nome: '   ', email: '' })).toEqual({ nome: 'Campo obrigatório.' });
    expect(erros({ nome: 'a'.repeat(121), email: '' })).toEqual({
      nome: 'Use no máximo 120 caracteres.',
    });
  });

  it('e-mail em branco é cliente sem e-mail; preenchido, segue a regra', () => {
    expect(clienteSchema.parse({ nome: ' Maria Souza ', email: '  ' })).toEqual({
      nome: 'Maria Souza',
      email: null,
    });
    expect(clienteSchema.parse({ nome: 'Maria', email: ' maria@exemplo.com ' })).toEqual({
      nome: 'Maria',
      email: 'maria@exemplo.com',
    });
    expect(erros({ nome: 'Maria', email: 'maria@' })).toEqual({
      email: 'E-mail inválido. Use o formato nome@dominio.com.',
    });
  });

  it('o formulário abre vazio no cadastro e com os dados na alteração', () => {
    expect(formularioDoCliente(null)).toEqual({ nome: '', email: '' });
    expect(
      formularioDoCliente({ id: 'c1', nome: 'Ana', email: null, criadoEm: new Date(0) }),
    ).toEqual({ nome: 'Ana', email: '' });
  });
});
