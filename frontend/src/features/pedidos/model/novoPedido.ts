import { z } from 'zod';

import { esquemaDaEscolha } from '@/shared/model/escolhaDeCadastro';
import { dinheiroPositivo, exigirValor } from '@/shared/model/validacoes';

// O formulário guarda nulo enquanto o campo está vazio; o schema transforma o nulo em "Campo
// obrigatório." e entrega os valores já sem nulo para o envio.
export const novoPedidoSchema = z.object({
  cliente: esquemaDaEscolha.nullable().transform(exigirValor),
  produto: esquemaDaEscolha.nullable().transform(exigirValor),
  valor: z.number().nullable().transform(exigirValor).pipe(dinheiroPositivo),
});

export type FormularioDoNovoPedido = z.input<typeof novoPedidoSchema>;
export type NovoPedido = z.output<typeof novoPedidoSchema>;

export const CAMPOS_DO_NOVO_PEDIDO = ['cliente', 'produto', 'valor'] as const;
export type CampoDoNovoPedido = (typeof CAMPOS_DO_NOVO_PEDIDO)[number];

export const FORMULARIO_VAZIO: FormularioDoNovoPedido = {
  cliente: null,
  produto: null,
  valor: null,
};

/** O formulário está pronto para enviar: o botão de criar só habilita com tudo válido. */
export function formularioCompleto(valores: FormularioDoNovoPedido): boolean {
  return novoPedidoSchema.safeParse(valores).success;
}

/** Por que a criação falhou, já no formato da tela: erro em cada campo e erro geral. */
export interface FalhaAoCriarPedido {
  erros: Partial<Record<CampoDoNovoPedido, string>>;
  geral: string | null;
}
