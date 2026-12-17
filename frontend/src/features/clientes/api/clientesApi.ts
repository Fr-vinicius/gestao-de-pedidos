import { z } from 'zod';

import { http, totaisDaLista } from '@/shared/api/http';
import type { components } from '@/shared/api/schema';
import { type FalhaDoFormulario, falhaDoFormulario } from '@/shared/model/erroDaApi';
import type { PaginaDaLista } from '@/shared/model/filtroDaLista';
import { textoDaOrdem } from '@/shared/model/ordemDaLista';

import {
  CAMPOS_DO_CLIENTE,
  type CampoDeOrdemDeClientes,
  type CampoDoCliente,
  type Cliente,
  type DadosDoCliente,
  type FiltroDeClientes,
} from '../model/cliente';

type ClienteResponse = components['schemas']['ClienteResponse'];
type CadastrarClienteRequest = components['schemas']['CadastrarClienteRequest'];

const esquemaDoCliente = z.object({
  id: z.string(),
  nome: z.string(),
  email: z.string().nullable(),
  criado_em: z.iso.datetime(),
}) satisfies z.ZodType<ClienteResponse>;

export interface BuscaDeClientes {
  /** Trecho do nome. */
  busca?: string;
  /** O nome inteiro, comparado como a API compara (sem maiúsculas e espaços a mais). */
  nome?: string;
  /** Campo e direção com os nomes da API, como `nome:asc`. */
  ordem?: string;
  pagina?: number;
  tamanho: number;
}

const CAMPO_DA_ORDEM_NA_API: Record<CampoDeOrdemDeClientes, string> = {
  nome: 'nome',
  email: 'email',
  data: 'criado_em',
};

export function clienteDeDto(dto: z.infer<typeof esquemaDoCliente>): Cliente {
  return { id: dto.id, nome: dto.nome, email: dto.email, criadoEm: new Date(dto.criado_em) };
}

/** O corpo do POST e do PUT: o PUT troca o cadastro inteiro, então o e-mail vai sempre, nulo ou não. */
export function corpoDoCliente(dados: DadosDoCliente): CadastrarClienteRequest {
  return { nome: dados.nome, email: dados.email };
}

/** A falha do cadastro ou da alteração no formato do formulário: erro no campo pelo nome do JSON. */
export function falhaAoSalvarCliente(erro: unknown): FalhaDoFormulario<CampoDoCliente> {
  return falhaDoFormulario(erro, CAMPOS_DO_CLIENTE);
}

function caminhoDaLista({ busca, nome, ordem, pagina, tamanho }: BuscaDeClientes): string {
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
  if (ordem) {
    parametros.set('ordem', ordem);
  }
  return `/customers?${parametros.toString()}`;
}

const caminhoDoCliente = (id: string) => `/customers/${encodeURIComponent(id)}`;

const lerCliente = (corpo: unknown) => clienteDeDto(esquemaDoCliente.parse(corpo));

export const clientesApi = {
  async listar(busca: BuscaDeClientes): Promise<Cliente[]> {
    const corpo = await http.get(caminhoDaLista(busca));
    return z.array(esquemaDoCliente).parse(corpo).map(clienteDeDto);
  },

  /** Uma página da lista da tela, com os totais dos headers. */
  async listarPagina(filtro: FiltroDeClientes): Promise<PaginaDaLista<Cliente>> {
    const { busca, pagina, tamanho } = filtro;
    const ordem = textoDaOrdem(filtro.ordem, CAMPO_DA_ORDEM_NA_API);
    const { corpo, cabecalhos } = await http.getComCabecalhos(
      caminhoDaLista({ busca, ordem, pagina, tamanho }),
    );
    return {
      itens: z.array(esquemaDoCliente).parse(corpo).map(clienteDeDto),
      ...totaisDaLista(cabecalhos),
    };
  },

  /** A mesma chave em todo reenvio do modal: nova tentativa não cadastra o cliente duas vezes. */
  async criar(dados: DadosDoCliente, chaveDeIdempotencia: string): Promise<Cliente> {
    return lerCliente(
      await http.post('/customers', corpoDoCliente(dados), { chaveDeIdempotencia }),
    );
  },

  async alterar(id: string, dados: DadosDoCliente): Promise<Cliente> {
    return lerCliente(await http.put(caminhoDoCliente(id), corpoDoCliente(dados)));
  },

  excluir: (id: string): Promise<void> => http.delete(caminhoDoCliente(id)),
};
