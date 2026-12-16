import { z } from 'zod';

import { nome } from './validacoes';

/**
 * O que um seletor de cadastro com busca guarda: um cadastro escolhido na lista (vai o id) ou o texto
 * digitado (vai o nome, e a API usa o cadastro com esse nome ou cadastra um novo). Nunca os dois.
 */
export type EscolhaDeCadastro =
  { tipo: 'existente'; id: string; nome: string } | { tipo: 'texto'; nome: string };

export const esquemaDaEscolha = z.discriminatedUnion('tipo', [
  z.object({ tipo: z.literal('existente'), id: z.string().min(1), nome: z.string() }),
  z.object({ tipo: z.literal('texto'), nome }),
]);

/** O nome como a API compara: sem espaços nas pontas, um espaço entre as palavras e em minúsculas. */
export function nomeComparavel(texto: string): string {
  return texto.trim().replace(/\s+/g, ' ').toLocaleLowerCase('pt-BR');
}

export function mesmoNome(a: string, b: string): boolean {
  return nomeComparavel(a) === nomeComparavel(b);
}
