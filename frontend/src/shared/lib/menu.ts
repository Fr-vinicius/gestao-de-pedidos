// A escolha de recolher o menu lateral persiste como a do tema: uma preferência de tela, sem dado
// pessoal nem de sessão.
export const CHAVE_DO_MENU = 'menu-recolhido';

/** A escolha guardada; nula se ninguém escolheu, e a largura da tela decide. */
export function menuRecolhidoGuardado(): boolean | null {
  const valor = localStorage.getItem(CHAVE_DO_MENU);
  return valor === 'sim' ? true : valor === 'nao' ? false : null;
}

export function guardarMenuRecolhido(recolhido: boolean): void {
  localStorage.setItem(CHAVE_DO_MENU, recolhido ? 'sim' : 'nao');
}
