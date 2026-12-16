import { z } from 'zod';

import { http, totaisDaLista } from '@/shared/api/http';
import type { components } from '@/shared/api/schema';
import { type FalhaDoFormulario, falhaDoFormulario } from '@/shared/model/erroDaApi';
import type { FiltroDaLista, PaginaDaLista } from '@/shared/model/filtroDaLista';

import {
  CAMPOS_DO_PRODUTO,
  type CampoDoProduto,
  type DadosDoProduto,
  type Produto,
} from '../model/produto';

type ProdutoResponse = components['schemas']['ProdutoResponse'];
type CadastrarProdutoRequest = components['schemas']['CadastrarProdutoRequest'];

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
  pagina?: number;
  tamanho: number;
}

export function produtoDeDto(dto: z.infer<typeof esquemaDoProduto>): Produto {
  return { id: dto.id, nome: dto.nome, preco: dto.preco, criadoEm: new Date(dto.criado_em) };
}

/** O corpo do POST e do PUT: o preço vai como número, com até duas casas. */
export function corpoDoProduto(dados: DadosDoProduto): CadastrarProdutoRequest {
  return { nome: dados.nome, preco: dados.preco };
}

/** A falha do cadastro ou da alteração no formato do formulário: erro no campo pelo nome do JSON. */
export function falhaAoSalvarProduto(erro: unknown): FalhaDoFormulario<CampoDoProduto> {
  return falhaDoFormulario(erro, CAMPOS_DO_PRODUTO);
}

function caminhoDaLista({ busca, nome, pagina, tamanho }: BuscaDeProdutos): string {
  const parametros = new URLSearchParams({ tamanho: String(tamanho) });
  if (pagina !== undefined) {
    parametros.set('pagina', String(pagina));
  }
  if (busca) {
    parametros.set('busca', busca);
  }
  if (nome) {
    parametros.set('nome', nome);
  }
  return `/products?${parametros.toString()}`;
}

const caminhoDoProduto = (id: string) => `/products/${encodeURIComponent(id)}`;

const lerProduto = (corpo: unknown) => produtoDeDto(esquemaDoProduto.parse(corpo));

export const produtosApi = {
  async listar(busca: BuscaDeProdutos): Promise<Produto[]> {
    const corpo = await http.get(caminhoDaLista(busca));
    return z.array(esquemaDoProduto).parse(corpo).map(produtoDeDto);
  },

  /** Uma página da lista da tela, com os totais dos headers. */
  async listarPagina({ busca, pagina, tamanho }: FiltroDaLista): Promise<PaginaDaLista<Produto>> {
    const { corpo, cabecalhos } = await http.getComCabecalhos(
      caminhoDaLista({ busca, pagina, tamanho }),
    );
    return {
      itens: z.array(esquemaDoProduto).parse(corpo).map(produtoDeDto),
      ...totaisDaLista(cabecalhos),
    };
  },

  /** A mesma chave em todo reenvio do modal: nova tentativa não cadastra o produto duas vezes. */
  async criar(dados: DadosDoProduto, chaveDeIdempotencia: string): Promise<Produto> {
    return lerProduto(await http.post('/products', corpoDoProduto(dados), { chaveDeIdempotencia }));
  },

  async alterar(id: string, dados: DadosDoProduto): Promise<Produto> {
    return lerProduto(await http.put(caminhoDoProduto(id), corpoDoProduto(dados)));
  },

  excluir: (id: string): Promise<void> => http.delete(caminhoDoProduto(id)),
};
