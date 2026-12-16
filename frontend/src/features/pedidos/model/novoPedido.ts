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

/** As seções obrigatórias e se cada uma está completa: o ponto verde e a contagem do rodapé. */
export function secoesCompletas(valores: FormularioDoNovoPedido): {
  cliente: boolean;
  produtoEValor: boolean;
} {
  return {
    cliente: novoPedidoSchema.shape.cliente.safeParse(valores.cliente).success,
    produtoEValor:
      novoPedidoSchema.shape.produto.safeParse(valores.produto).success &&
      novoPedidoSchema.shape.valor.safeParse(valores.valor).success,
  };
}

export interface CandidatoDeCliente {
  id: string;
  nome: string;
  email: string | null;
  criadoEm: Date;
}

export interface CandidatoDeProduto {
  id: string;
  nome: string;
  preco: number;
  criadoEm: Date;
}

/** O 422 de nome com mais de um cadastro: o campo e os cadastros da conta para escolher. */
export type Ambiguidade =
  | { campo: 'cliente'; candidatos: CandidatoDeCliente[] }
  | { campo: 'produto'; candidatos: CandidatoDeProduto[] };

export const MENSAGEM_DE_AMBIGUIDADE = {
  cliente: 'Mais de um cliente com esse nome. Selecionar o cliente na lista.',
  produto: 'Mais de um produto com esse nome. Selecionar o produto na lista.',
} as const;

/** Por que a criação falhou, já no formato da tela: erro em cada campo, candidatos e erro geral. */
export interface FalhaAoCriarPedido {
  erros: Partial<Record<CampoDoNovoPedido, string>>;
  ambiguidade: Ambiguidade | null;
  geral: string | null;
}
