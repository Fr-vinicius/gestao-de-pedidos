import { afterEach, describe, expect, it } from 'vitest';

import { CHAVE_DO_MENU, guardarMenuRecolhido, menuRecolhidoGuardado } from './menu';

afterEach(() => {
  localStorage.clear();
});

describe('menu recolhido', () => {
  it('sem escolha guardada, não decide', () => {
    expect(menuRecolhidoGuardado()).toBeNull();
  });

  it('guarda e lê a escolha', () => {
    guardarMenuRecolhido(true);
    expect(localStorage.getItem(CHAVE_DO_MENU)).toBe('sim');
    expect(menuRecolhidoGuardado()).toBe(true);

    guardarMenuRecolhido(false);
    expect(menuRecolhidoGuardado()).toBe(false);
  });

  it('valor estranho no armazenamento conta como sem escolha', () => {
    localStorage.setItem(CHAVE_DO_MENU, 'talvez');
    expect(menuRecolhidoGuardado()).toBeNull();
  });
});
