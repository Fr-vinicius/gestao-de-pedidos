import { z } from 'zod';

import { http } from '@/shared/api/http';
import type { components } from '@/shared/api/schema';

import type { Cliente } from '../model/cliente';

type ClienteResponse = components['schemas']['ClienteResponse'];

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
  tamanho: number;
}

export function clienteDeDto(dto: z.infer<typeof esquemaDoCliente>): Cliente {
  return { id: dto.id, nome: dto.nome, email: dto.email, criadoEm: new Date(dto.criado_em) };
}

export const clientesApi = {
  async listar({ busca, nome, tamanho }: BuscaDeClientes): Promise<Cliente[]> {
    const parametros = new URLSearchParams({ tamanho: String(tamanho) });
    if (busca) {
      parametros.set('busca', busca);
    }
    if (nome) {
      parametros.set('nome', nome);
    }
    const corpo = await http.get(`/customers?${parametros.toString()}`);
    return z.array(esquemaDoCliente).parse(corpo).map(clienteDeDto);
  },
};
