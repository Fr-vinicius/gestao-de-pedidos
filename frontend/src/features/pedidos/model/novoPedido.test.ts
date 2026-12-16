import { describe, expect, it } from 'vitest';

import { FORMULARIO_VAZIO, novoPedidoSchema, secoesCompletas } from './novoPedido';

const MARIA = { tipo: 'existente', id: 'c1', nome: 'Maria Souza' } as const;
const CURSO = { tipo: 'existente', id: 'p1', nome: 'Curso de Excel' } as const;

function mensagens(valores: unknown): Record<string, string | undefined> {
  const resultado = novoPedidoSchema.safeParse(valores);
  return Object.fromEntries(
    (resultado.error?.issues ?? []).map((problema) => [String(problema.path[0]), problema.message]),
  );
}

describe('schema do novo pedido', () => {
  it('campos vazios são obrigatórios, com o texto do backend', () => {
    expect(mensagens(FORMULARIO_VAZIO)).toEqual({
      cliente: 'Campo obrigatório.',
      produto: 'Campo obrigatório.',
      valor: 'Campo obrigatório.',
    });
  });

  it('valor segue as regras do backend', () => {
    expect(mensagens({ cliente: MARIA, produto: CURSO, valor: 0 })).toEqual({
      valor: 'Valor deve ser maior que zero.',
    });
    expect(mensagens({ cliente: MARIA, produto: CURSO, valor: 1.234 })).toEqual({
      valor: 'Use no máximo duas casas decimais.',
    });
  });

  it('texto digitado leva o nome sem espaços nas pontas e até 120 caracteres', () => {
    expect(
      novoPedidoSchema.parse({
        cliente: { tipo: 'texto', nome: ' Pedro ' },
        produto: CURSO,
        valor: 10,
      }).cliente,
    ).toEqual({ tipo: 'texto', nome: 'Pedro' });
    expect(
      mensagens({ cliente: { tipo: 'texto', nome: 'a'.repeat(121) }, produto: CURSO, valor: 10 }),
    ).toEqual({ cliente: 'Use no máximo 120 caracteres.' });
  });

  it('as seções completam com o cliente, e com o produto e um valor válido', () => {
    expect(secoesCompletas(FORMULARIO_VAZIO)).toEqual({ cliente: false, produtoEValor: false });
    expect(secoesCompletas({ cliente: MARIA, produto: CURSO, valor: 0 })).toEqual({
      cliente: true,
      produtoEValor: false,
    });
    expect(secoesCompletas({ cliente: MARIA, produto: CURSO, valor: 249.9 })).toEqual({
      cliente: true,
      produtoEValor: true,
    });
  });

  it('texto digitado, sem escolher na lista, completa a seção', () => {
    expect(
      secoesCompletas({
        cliente: { tipo: 'texto', nome: 'Pedro Alves' },
        produto: { tipo: 'texto', nome: 'Teclado' },
        valor: 89.9,
      }),
    ).toEqual({ cliente: true, produtoEValor: true });
  });
});
