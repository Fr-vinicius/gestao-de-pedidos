import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it } from 'vitest';

import { aplicarTema, CHAVE_DO_TEMA } from '@/shared/lib/tema';

import { ThemeToggle } from './ThemeToggle';

afterEach(() => {
  localStorage.clear();
  delete document.documentElement.dataset.theme;
});

describe('ThemeToggle', () => {
  it('no tema claro, oferece o escuro', () => {
    aplicarTema('light');
    render(<ThemeToggle />);

    expect(screen.getByRole('button', { name: 'Usar tema escuro' })).toBeInTheDocument();
  });

  it('alterna o tema, guarda a escolha e atualiza o rótulo', async () => {
    aplicarTema('light');
    const usuario = userEvent.setup();
    render(<ThemeToggle />);

    await usuario.click(screen.getByRole('button', { name: 'Usar tema escuro' }));

    expect(document.documentElement).toHaveAttribute('data-theme', 'dark');
    expect(localStorage.getItem(CHAVE_DO_TEMA)).toBe('dark');
    expect(screen.getByRole('button', { name: 'Usar tema claro' })).toHaveFocus();

    await usuario.keyboard('{Enter}');

    expect(document.documentElement).toHaveAttribute('data-theme', 'light');
    expect(localStorage.getItem(CHAVE_DO_TEMA)).toBe('light');
  });

  it('duas instâncias enxergam o mesmo tema', async () => {
    aplicarTema('light');
    render(
      <>
        <ThemeToggle />
        <ThemeToggle />
      </>,
    );

    await userEvent.click(screen.getAllByRole('button')[0]!);

    expect(screen.getAllByRole('button', { name: 'Usar tema claro' })).toHaveLength(2);
  });
});
