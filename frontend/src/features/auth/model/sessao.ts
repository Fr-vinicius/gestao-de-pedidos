import { z } from 'zod';

import { email, nome, senhaDeEntrada, senhaNova } from '@/shared/model/validacoes';

export const entradaSchema = z.object({
  email,
  senha: senhaDeEntrada,
});

export const cadastroSchema = z.object({
  nomeDaConta: nome,
  nome,
  email,
  senha: senhaNova,
});

export type DadosDeEntrada = z.infer<typeof entradaSchema>;
export type DadosDeCadastro = z.infer<typeof cadastroSchema>;

export interface UsuarioAtual {
  usuario: { id: string; nome: string; email: string };
  conta: { id: string; nome: string };
}

/**
 * - restaurando: a tela acabou de abrir e a sessão está sendo recuperada pelo cookie de refresh.
 * - anonima: sem sessão. O motivo decide o aviso no login e se a rota pedida é guardada.
 * - autenticada: há access token em memória.
 * - falha: não foi possível saber (sem conexão, erro do servidor); a tela oferece tentar de novo.
 */
export type EstadoDaSessao =
  | { tipo: 'restaurando' }
  | { tipo: 'anonima'; motivo: 'sem-sessao' | 'expirada' | 'saiu' }
  | { tipo: 'autenticada' }
  | { tipo: 'falha'; erro: unknown };

/**
 * Para onde ir depois de entrar: a rota que a pessoa tentou abrir, se for uma rota interna, ou a
 * inicial. Só caminho que começa com uma barra, para o endereço guardado não levar a outro site.
 */
export function destinoDepoisDeEntrar(estadoDaNavegacao: unknown, inicio: string): string {
  if (typeof estadoDaNavegacao !== 'object' || estadoDaNavegacao === null) {
    return inicio;
  }
  const de: unknown = (estadoDaNavegacao as { de?: unknown }).de;
  // "//site" e "/\site" o navegador lê como outro endereço.
  if (typeof de !== 'string' || !/^\/(?![/\\])/.test(de)) {
    return inicio;
  }
  return de;
}
