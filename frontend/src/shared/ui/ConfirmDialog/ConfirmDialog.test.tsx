import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import { ConfirmDialog } from './ConfirmDialog';

function abrir() {
  const aoConfirmar = vi.fn();
  const aoCancelar = vi.fn();
  render(
    <ConfirmDialog
      titulo="Sair sem criar o pedido?"
      descricao="Os dados preenchidos serão descartados."
      rotuloConfirmar="Descartar pedido"
      rotuloCancelar="Continuar editando"
      aoConfirmar={aoConfirmar}
      aoCancelar={aoCancelar}
    />,
  );
  return { aoConfirmar, aoCancelar };
}

describe('ConfirmDialog', () => {
  it('é um alertdialog com título e descrição, e o foco começa no cancelar', () => {
    abrir();
    const dialogo = screen.getByRole('alertdialog', { name: 'Sair sem criar o pedido?' });

    expect(dialogo).toHaveAccessibleDescription('Os dados preenchidos serão descartados.');
    expect(dialogo).toHaveAttribute('aria-modal', 'true');
    expect(screen.getByRole('button', { name: 'Continuar editando' })).toHaveFocus();
  });

  it('confirmar e cancelar chamam cada um a sua ação', async () => {
    const { aoConfirmar, aoCancelar } = abrir();

    await userEvent.click(screen.getByRole('button', { name: 'Descartar pedido' }));
    await userEvent.click(screen.getByRole('button', { name: 'Continuar editando' }));

    expect(aoConfirmar).toHaveBeenCalledOnce();
    expect(aoCancelar).toHaveBeenCalledOnce();
  });

  it('Esc e o clique fora cancelam', async () => {
    const { aoCancelar, aoConfirmar } = abrir();

    await userEvent.keyboard('{Escape}');
    await userEvent.click(screen.getByRole('alertdialog').parentElement as HTMLElement);

    expect(aoCancelar).toHaveBeenCalledTimes(2);
    expect(aoConfirmar).not.toHaveBeenCalled();
  });

  it('prende o Tab entre os dois botões', async () => {
    abrir();
    const usuario = userEvent.setup();

    await usuario.tab();
    expect(screen.getByRole('button', { name: 'Descartar pedido' })).toHaveFocus();
    await usuario.tab();
    expect(screen.getByRole('button', { name: 'Continuar editando' })).toHaveFocus();
  });
});
