import { describe, expect, it } from 'vitest';

import { esquemaDaEscolha, mesmoNome } from './escolhaDeCadastro';

describe('escolha de cadastro', () => {
  it('aceita um cadastro existente pelo id ou o texto digitado, e nunca os dois', () => {
    expect(esquemaDaEscolha.parse({ tipo: 'existente', id: 'c1', nome: 'Maria' })).toEqual({
      tipo: 'existente',
      id: 'c1',
      nome: 'Maria',
    });
    expect(esquemaDaEscolha.parse({ tipo: 'texto', nome: '  Maria Souza ' })).toEqual({
      tipo: 'texto',
      nome: 'Maria Souza',
    });
    expect(
      esquemaDaEscolha.safeParse({ tipo: 'texto', nome: '  ' }).error?.issues[0]?.message,
    ).toBe('Campo obrigatório.');
    expect(
      esquemaDaEscolha.safeParse({ tipo: 'texto', nome: 'a'.repeat(121) }).error?.issues[0]
        ?.message,
    ).toBe('Use no máximo 120 caracteres.');
  });

  it('compara nomes como a API: sem maiúsculas, espaços nas pontas e espaços repetidos', () => {
    expect(mesmoNome('  Maria   Souza ', 'maria souza')).toBe(true);
    expect(mesmoNome('Maria Souza', 'Maria Sousa')).toBe(false);
    expect(mesmoNome('João', 'joao')).toBe(false);
  });
});
