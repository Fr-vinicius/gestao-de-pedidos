import { describe, expect, it } from 'vitest';

import { formularioDoProduto, produtoSchema } from './produto';

function erros(valores: { nome: string; preco: number | null }) {
  const resultado = produtoSchema.safeParse(valores);
  return resultado.success
    ? {}
    : Object.fromEntries(resultado.error.issues.map((erro) => [erro.path[0], erro.message]));
}

describe('produto', () => {
  it('nome e preço obrigatórios, com as mensagens do backend', () => {
    expect(erros({ nome: ' ', preco: null })).toEqual({
      nome: 'Campo obrigatório.',
      preco: 'Campo obrigatório.',
    });
    expect(erros({ nome: 'a'.repeat(121), preco: 10 })).toEqual({
      nome: 'Use no máximo 120 caracteres.',
    });
  });

  it('preço maior que zero, até duas casas e até o limite do banco', () => {
    expect(erros({ nome: 'Curso', preco: 0 })).toEqual({
      preco: 'Valor deve ser maior que zero.',
    });
    expect(erros({ nome: 'Curso', preco: 10.505 })).toEqual({
      preco: 'Use no máximo duas casas decimais.',
    });
    expect(erros({ nome: 'Curso', preco: 10_000_000_000 })).toEqual({
      preco: 'Valor acima do limite de R$ 9.999.999.999,99.',
    });
    expect(produtoSchema.parse({ nome: ' Curso de Excel ', preco: 249.9 })).toEqual({
      nome: 'Curso de Excel',
      preco: 249.9,
    });
  });

  it('o formulário abre vazio no cadastro e com os dados na alteração', () => {
    expect(formularioDoProduto(null)).toEqual({ nome: '', preco: null });
    expect(
      formularioDoProduto({ id: 'p1', nome: 'Mouse', preco: 89.9, criadoEm: new Date(0) }),
    ).toEqual({ nome: 'Mouse', preco: 89.9 });
  });
});
