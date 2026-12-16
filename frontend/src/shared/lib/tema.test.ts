import { afterEach, describe, expect, it, vi } from 'vitest';

import { aplicarTema, CHAVE_DO_TEMA, guardarTema, resolverTema, temaAplicado } from './tema';

function sistemaPrefere(tema: 'light' | 'dark') {
  vi.stubGlobal('matchMedia', (consulta: string) => ({
    matches: consulta === '(prefers-color-scheme: dark)' && tema === 'dark',
  }));
}

afterEach(() => {
  vi.unstubAllGlobals();
  localStorage.clear();
  delete document.documentElement.dataset.theme;
});

describe('tema', () => {
  it('na primeira visita, segue a preferência do sistema', () => {
    sistemaPrefere('dark');
    expect(resolverTema()).toBe('dark');

    sistemaPrefere('light');
    expect(resolverTema()).toBe('light');
  });

  it('a escolha guardada vence a preferência do sistema', () => {
    sistemaPrefere('dark');
    localStorage.setItem(CHAVE_DO_TEMA, 'light');

    expect(resolverTema()).toBe('light');
  });

  it('valor estranho no armazenamento é ignorado', () => {
    sistemaPrefere('dark');
    localStorage.setItem(CHAVE_DO_TEMA, 'roxo');

    expect(resolverTema()).toBe('dark');
  });

  it('aplica o tema no data-theme do <html>', () => {
    aplicarTema('dark');

    expect(document.documentElement).toHaveAttribute('data-theme', 'dark');
    expect(temaAplicado()).toBe('dark');
  });

  it('guardar a escolha grava só o tema no localStorage', () => {
    guardarTema('dark');

    expect(localStorage.getItem(CHAVE_DO_TEMA)).toBe('dark');
    expect(localStorage).toHaveLength(1);
    expect(temaAplicado()).toBe('dark');
  });
});
