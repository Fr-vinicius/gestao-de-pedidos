import { z } from 'zod';

import { email, nome } from '@/shared/model/validacoes';

export interface Cliente {
  id: string;
  nome: string;
  email: string | null;
  criadoEm: Date;
}

// O e-mail é opcional: em branco vira nulo (cliente sem e-mail); preenchido, segue a regra de e-mail.
export const clienteSchema = z.object({
  nome,
  email: z
    .string()
    .trim()
    .transform((texto) => (texto === '' ? null : texto))
    .pipe(email.nullable()),
});

export type FormularioDoCliente = z.input<typeof clienteSchema>;
/** O cliente que o formulário envia, no cadastro e na alteração. */
export type DadosDoCliente = z.output<typeof clienteSchema>;

export const CAMPOS_DO_CLIENTE = ['nome', 'email'] as const;
export type CampoDoCliente = (typeof CAMPOS_DO_CLIENTE)[number];

/** O formulário aberto: vazio para o cadastro, com os dados do cliente para a alteração. */
export function formularioDoCliente(cliente: Cliente | null): FormularioDoCliente {
  return { nome: cliente?.nome ?? '', email: cliente?.email ?? '' };
}
