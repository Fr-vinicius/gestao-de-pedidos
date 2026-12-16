import { z } from 'zod';

// Os textos e os limites são os do domínio no backend (docs/API.md, "Login seguro"): a pessoa vê a
// mesma mensagem, seja o erro pego aqui ou devolvido pela API.
export const MENSAGENS = {
  obrigatorio: 'Campo obrigatório.',
  nomeLongo: 'Use no máximo 120 caracteres.',
  emailInvalido: 'E-mail inválido. Use o formato nome@dominio.com.',
  senhaForaDoTamanho: 'Senha deve ter de 8 a 128 caracteres.',
  valorNaoPositivo: 'Valor deve ser maior que zero.',
  casasDecimais: 'Use no máximo duas casas decimais.',
  valorAcimaDoLimite: 'Valor acima do limite de R$ 9.999.999.999,99.',
} as const;

const TAMANHO_MAXIMO_DE_NOME = 120;
const TAMANHO_MAXIMO_DE_EMAIL = 254;
const TAMANHO_MINIMO_DE_SENHA = 8;
const TAMANHO_MAXIMO_DE_SENHA = 128;
/** O maior valor que cabe em numeric(12,2), como no domínio. */
export const VALOR_MAXIMO = 9_999_999_999.99;

// Mesma conferência de formato do domínio: parte local, um arroba e um domínio com ponto.
function temFormatoDeEmail(endereco: string): boolean {
  if (endereco.length > TAMANHO_MAXIMO_DE_EMAIL || /\s/.test(endereco)) {
    return false;
  }
  const arroba = endereco.indexOf('@');
  if (arroba <= 0 || arroba !== endereco.lastIndexOf('@')) {
    return false;
  }
  const dominio = endereco.slice(arroba + 1);
  const ponto = dominio.lastIndexOf('.');
  return ponto > 0 && ponto < dominio.length - 1 && !dominio.includes('..');
}

export const obrigatorio = z.string().trim().min(1, MENSAGENS.obrigatorio);

export const nome = obrigatorio.max(TAMANHO_MAXIMO_DE_NOME, MENSAGENS.nomeLongo);

export const email = obrigatorio.refine(temFormatoDeEmail, MENSAGENS.emailInvalido);

/** Senha nova: o tamanho é conferido sem cortar espaços, como no domínio. */
export const senhaNova = z
  .string()
  .min(1, MENSAGENS.obrigatorio)
  .min(TAMANHO_MINIMO_DE_SENHA, MENSAGENS.senhaForaDoTamanho)
  .max(TAMANHO_MAXIMO_DE_SENHA, MENSAGENS.senhaForaDoTamanho);

/** Senha para entrar: só obrigatória, como no backend, para não contar a regra a quem tenta. */
export const senhaDeEntrada = z.string().min(1, MENSAGENS.obrigatorio);

/** Dinheiro do pedido e do preço: maior que zero, até duas casas, sem arredondar, até o limite. */
export const dinheiroPositivo = z
  .number({ error: MENSAGENS.obrigatorio })
  .positive(MENSAGENS.valorNaoPositivo)
  .refine((valor) => Number.isInteger(Math.round(valor * 1e6) / 1e4), MENSAGENS.casasDecimais)
  .refine((valor) => valor <= VALOR_MAXIMO, MENSAGENS.valorAcimaDoLimite);

/**
 * Para campos que o formulário guarda como nulo enquanto vazios (seletor, dinheiro): nulo vira
 * "Campo obrigatório." e o tipo de saída deixa de aceitar nulo. Uso: `.nullable().transform(exigirValor)`.
 */
export function exigirValor<T>(valor: T | null, contexto: z.RefinementCtx): T {
  if (valor === null) {
    contexto.addIssue({ code: 'custom', message: MENSAGENS.obrigatorio });
    return z.NEVER;
  }
  return valor;
}
