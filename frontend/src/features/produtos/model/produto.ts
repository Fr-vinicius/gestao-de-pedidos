import { z } from 'zod';

import type { FiltroOrdenado } from '@/shared/model/filtroDaLista';
import type { OrdenacaoDaLista } from '@/shared/model/ordemDaLista';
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

/** As colunas ordenáveis da lista, com os nomes que vão na URL. */
export const CAMPOS_DE_ORDEM_DE_PRODUTOS = ['nome', 'preco', 'data'] as const;
export type CampoDeOrdemDeProdutos = (typeof CAMPOS_DE_ORDEM_DE_PRODUTOS)[number];

// Sem escolha, a lista sai por nome, como a API. O nome começa de A a Z; preço e data, do maior.
export const ORDENACAO_DE_PRODUTOS: OrdenacaoDaLista<CampoDeOrdemDeProdutos> = {
  campos: CAMPOS_DE_ORDEM_DE_PRODUTOS,
  padrao: { campo: 'nome', direcao: 'asc' },
  direcaoInicial: { nome: 'asc', preco: 'desc', data: 'desc' },
};

export type FiltroDeProdutos = FiltroOrdenado<CampoDeOrdemDeProdutos>;
