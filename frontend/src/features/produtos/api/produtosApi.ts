import { z } from 'zod';

import { http } from '@/shared/api/http';
import type { components } from '@/shared/api/schema';

import type { Produto } from '../model/produto';

type ProdutoResponse = components['schemas']['ProdutoResponse'];

const esquemaDoProduto = z.object({
  id: z.string(),
  nome: z.string(),
  preco: z.number(),
  criado_em: z.iso.datetime(),
}) satisfies z.ZodType<ProdutoResponse>;

export interface BuscaDeProdutos {
  /** Trecho do nome. */
  busca?: string;
  /** O nome inteiro, comparado como a API compara (sem maiúsculas e espaços a mais). */
  nome?: string;
  tamanho: number;
}

export function produtoDeDto(dto: z.infer<typeof esquemaDoProduto>): Produto {
  return { id: dto.id, nome: dto.nome, preco: dto.preco, criadoEm: new Date(dto.criado_em) };
}

export const produtosApi = {
  async listar({ busca, nome, tamanho }: BuscaDeProdutos): Promise<Produto[]> {
    const parametros = new URLSearchParams({ tamanho: String(tamanho) });
    if (busca) {
      parametros.set('busca', busca);
    }
    if (nome) {
      parametros.set('nome', nome);
    }
    const corpo = await http.get(`/products?${parametros.toString()}`);
    return z.array(esquemaDoProduto).parse(corpo).map(produtoDeDto);
  },
};
