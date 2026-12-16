import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';

import { ConfirmDialog } from './ConfirmDialog';

function abrir(extra: { confirmando?: boolean; erro?: string } = {}) {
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
      {...extra}
    />,
  );
  return { aoConfirmar, aoCancelar };
}

function AbertoPorBotao() {
  const [aberto, setAberto] = useState(false);
  return (
    <>
      <button type="button" onClick={() => setAberto(true)}>
        Excluir Maria Souza
      </button>
      {aberto && (
        <ConfirmDialog
          titulo="Excluir cliente Maria Souza?"
          descricao="A exclusão não pode ser desfeita."
          rotuloConfirmar="Excluir cliente"
          rotuloCancelar="Cancelar"
          aoConfirmar={() => setAberto(false)}
          aoCancelar={() => setAberto(false)}
        />
      )}
    </>
  );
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

  it('ao fechar, o foco volta ao botão que abriu', async () => {
    const usuario = userEvent.setup();
    render(<AbertoPorBotao />);

    await usuario.click(screen.getByRole('button', { name: 'Excluir Maria Souza' }));
    expect(screen.getByRole('button', { name: 'Cancelar' })).toHaveFocus();
    await usuario.keyboard('{Escape}');

    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Excluir Maria Souza' })).toHaveFocus();
  });

  it('o erro da ação aparece dentro do diálogo, que continua aberto', () => {
    abrir({ erro: 'Cliente com pedidos não pode ser excluído.' });

    expect(screen.getByRole('alertdialog')).toContainElement(screen.getByRole('alert'));
    expect(screen.getByRole('alert')).toHaveTextContent(
      'Cliente com pedidos não pode ser excluído.',
    );
  });

  it('confirmando, o botão mostra o spinner e nada cancela', async () => {
    const { aoCancelar } = abrir({ confirmando: true });

    await userEvent.keyboard('{Escape}');
    await userEvent.click(screen.getByRole('alertdialog').parentElement as HTMLElement);

    expect(screen.getByRole('button', { name: 'Descartar pedido' })).toHaveAttribute(
      'aria-busy',
      'true',
    );
    expect(screen.getByRole('button', { name: 'Continuar editando' })).toBeDisabled();
    expect(aoCancelar).not.toHaveBeenCalled();
  });
});
