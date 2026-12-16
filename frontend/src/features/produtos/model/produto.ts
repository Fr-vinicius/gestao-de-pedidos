import { z } from 'zod';

import { dinheiroPositivo, exigirValor, nome } from '@/shared/model/validacoes';

export interface Produto {
  id: string;
  nome: string;
  preco: number;
  criadoEm: Date;
}

// O formulário guarda nulo enquanto o preço está vazio; o schema transforma o nulo em "Campo
// obrigatório." e entrega o preço já sem nulo para o envio.
export const produtoSchema = z.object({
  nome,
  preco: z.number().nullable().transform(exigirValor).pipe(dinheiroPositivo),
});

export type FormularioDoProduto = z.input<typeof produtoSchema>;
/** O produto que o formulário envia, no cadastro e na alteração. */
export type DadosDoProduto = z.output<typeof produtoSchema>;

export const CAMPOS_DO_PRODUTO = ['nome', 'preco'] as const;
export type CampoDoProduto = (typeof CAMPOS_DO_PRODUTO)[number];

/** O formulário aberto: vazio para o cadastro, com os dados do produto para a alteração. */
export function formularioDoProduto(produto: Produto | null): FormularioDoProduto {
  return { nome: produto?.nome ?? '', preco: produto?.preco ?? null };
}
