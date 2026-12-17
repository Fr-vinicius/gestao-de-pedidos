// A regra se repete em public/tema.js, que roda antes do bundle para a página não piscar no tema
// errado. Mudou aqui, muda lá.
export type Tema = 'light' | 'dark';

/** Chave do tema no localStorage. Além dela, só a do menu recolhido (lib/menu.ts). */
export const CHAVE_DO_TEMA = 'tema';

function temaGuardado(): Tema | null {
  const valor = localStorage.getItem(CHAVE_DO_TEMA);
  return valor === 'light' || valor === 'dark' ? valor : null;
}

/** A escolha guardada vence; sem escolha, segue a preferência do sistema. */
export function resolverTema(): Tema {
  return temaGuardado() ?? (matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
}

export function temaAplicado(): Tema {
  return document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light';
}

export function aplicarTema(tema: Tema): void {
  document.documentElement.dataset.theme = tema;
}

export function guardarTema(tema: Tema): void {
  localStorage.setItem(CHAVE_DO_TEMA, tema);
  aplicarTema(tema);
}
