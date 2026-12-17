import { ErroDaApi } from '@/shared/model/erroDaApi';

/** As perguntas de exemplo do enunciado, sugeridas no assistente enquanto a conversa está vazia. */
export const EXEMPLOS = [
  'Quantos pedidos temos hoje?',
  'Qual o tempo médio para aprovar os pedidos?',
  'Quantos pedidos estão pendentes?',
  'Qual o valor total de pedidos finalizados este mês?',
] as const;

/** O mesmo limite do backend (docs/API.md, "Perguntas sobre os pedidos"). */
export const TAMANHO_MAXIMO_DA_PERGUNTA = 300;

/** Uma ferramenta que rodou para a resposta: o que o modelo pediu e o que o servidor devolveu. */
export interface ConsultaUsada {
  ferramenta: string;
  argumentos: Readonly<Record<string, unknown>>;
  resultado: Readonly<Record<string, unknown>>;
}

export interface RespostaDaPergunta {
  texto: string;
  consultas: readonly ConsultaUsada[];
}

const NOMES_DAS_FERRAMENTAS: Readonly<Record<string, string>> = {
  contar_pedidos: 'Contagem de pedidos',
  somar_valor_pedidos: 'Soma do valor',
  tempo_medio_aprovacao: 'Tempo médio de aprovação',
  listar_pedidos: 'Lista de pedidos',
  ranking_produtos: 'Ranking de produtos',
  ranking_clientes: 'Ranking de clientes',
};

/** O nome da consulta para quem lê; ferramenta nova sem nome aparece como a API escreveu. */
export function nomeDaConsulta(ferramenta: string): string {
  return NOMES_DAS_FERRAMENTAS[ferramenta] ?? ferramenta;
}

/** Uma fala da conversa: a pergunta enviada, a resposta da API ou o erro que a pergunta recebeu. */
export type MensagemDaConversa =
  | { id: number; tipo: 'pergunta'; texto: string }
  | { id: number; tipo: 'resposta'; resposta: RespostaDaPergunta }
  | { id: number; tipo: 'erro'; texto: string };

/** O mesmo texto do 503 `perguntas.desativado`, para o aviso aparecer antes da primeira pergunta. */
export const TEXTO_DO_MODULO_DESATIVADO =
  'Módulo de perguntas desativado. Configurar a chave do provedor no .env.';

/** O módulo responde 503 com este código quando a chave do provedor não está no .env. */
export function moduloDesativado(erro: unknown): erro is ErroDaApi {
  return erro instanceof ErroDaApi && erro.codigo === 'perguntas.desativado';
}

export interface Trecho {
  texto: string;
  numero: boolean;
}

// Valores como o backend escreve em pt-BR: "R$ 1.549,90", "4 min 12 s", "12,4%", "17/12/26 11:32" e
// números soltos ("12", "4.870"). A ordem importa: o mais longo antes do que ele contém.
const NUMEROS = new RegExp(
  [
    String.raw`R\$\s?\d{1,3}(?:\.\d{3})*(?:,\d{2})?`,
    String.raw`\d{2}/\d{2}/\d{2,4}(?:\s\d{2}:\d{2})?`,
    String.raw`\d+\s(?:d|h|min|s)(?:\s\d+\s(?:h|min|s))?\b`,
    String.raw`\d+(?:,\d+)?%`,
    String.raw`\d{1,3}(?:\.\d{3})+(?:,\d+)?`,
    String.raw`\d+(?:,\d+)?`,
  ].join('|'),
  'g',
);

/** A resposta em trechos, com os números separados para o balão destacar. */
export function trechosDaResposta(texto: string): Trecho[] {
  const trechos: Trecho[] = [];
  let inicio = 0;
  for (const achado of texto.matchAll(NUMEROS)) {
    if (achado.index > inicio) {
      trechos.push({ texto: texto.slice(inicio, achado.index), numero: false });
    }
    trechos.push({ texto: achado[0], numero: true });
    inicio = achado.index + achado[0].length;
  }
  if (inicio < texto.length) {
    trechos.push({ texto: texto.slice(inicio), numero: false });
  }
  return trechos;
}

/** "periodo: hoje · status: Pendente": os argumentos numa linha, para conferir o que foi consultado. */
export function argumentosEmTexto(argumentos: Readonly<Record<string, unknown>>): string {
  return Object.entries(argumentos)
    .map(([campo, valor]) => `${campo}: ${String(valor)}`)
    .join(' · ');
}
