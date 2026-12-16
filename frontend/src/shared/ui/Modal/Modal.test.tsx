import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';

import { Modal } from './Modal';

/** Um botão que abre o modal com um formulário de dois campos, como as telas usam. */
function Cenario({ aoFechar, bloqueado = false }: { aoFechar: () => void; bloqueado?: boolean }) {
  const [aberto, setAberto] = useState(false);
  return (
    <>
      <button type="button" onClick={() => setAberto(true)}>
        Novo cliente
      </button>
      {aberto && (
        <Modal
          titulo="Novo cliente"
          bloqueado={bloqueado}
          aoFechar={() => {
            aoFechar();
            setAberto(false);
          }}
        >
          <label>
            Nome
            <input />
          </label>
          <button type="button">Salvar cliente</button>
        </Modal>
      )}
    </>
  );
}

async function abrir(props: { bloqueado?: boolean } = {}) {
  const aoFechar = vi.fn();
  const usuario = userEvent.setup();
  render(<Cenario aoFechar={aoFechar} {...props} />);
  await usuario.click(screen.getByRole('button', { name: 'Novo cliente' }));
  return { aoFechar, usuario };
}

describe('Modal', () => {
  it('é um diálogo modal com o título como nome, e o foco começa no primeiro campo', async () => {
    await abrir();

    const dialogo = screen.getByRole('dialog', { name: 'Novo cliente' });
    expect(dialogo).toHaveAttribute('aria-modal', 'true');
    expect(screen.getByRole('textbox', { name: 'Nome' })).toHaveFocus();
  });

  it('prende o Tab dentro do diálogo', async () => {
    const { usuario } = await abrir();

    await usuario.tab();
    expect(screen.getByRole('button', { name: 'Salvar cliente' })).toHaveFocus();
    await usuario.tab();
    expect(screen.getByRole('button', { name: 'Fechar' })).toHaveFocus();
    await usuario.tab();
    expect(screen.getByRole('textbox', { name: 'Nome' })).toHaveFocus();
    await usuario.tab({ shift: true });
    expect(screen.getByRole('button', { name: 'Fechar' })).toHaveFocus();
  });

  it('Esc fecha e o foco volta ao botão que abriu', async () => {
    const { aoFechar, usuario } = await abrir();

    await usuario.keyboard('{Escape}');

    expect(aoFechar).toHaveBeenCalledOnce();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Novo cliente' })).toHaveFocus();
  });

  it('"Fechar" e o clique fora também fecham', async () => {
    const { aoFechar, usuario } = await abrir();

    await usuario.click(screen.getByRole('dialog').parentElement as HTMLElement);
    expect(aoFechar).toHaveBeenCalledOnce();

    await usuario.click(screen.getByRole('button', { name: 'Novo cliente' }));
    await usuario.click(screen.getByRole('button', { name: 'Fechar' }));
    expect(aoFechar).toHaveBeenCalledTimes(2);
  });

  it('o clique dentro do diálogo não fecha', async () => {
    const { aoFechar, usuario } = await abrir();

    await usuario.click(screen.getByRole('textbox', { name: 'Nome' }));

    expect(aoFechar).not.toHaveBeenCalled();
  });

  it('bloqueado durante o envio, nada fecha', async () => {
    const { aoFechar, usuario } = await abrir({ bloqueado: true });

    await usuario.keyboard('{Escape}');
    await usuario.click(screen.getByRole('dialog').parentElement as HTMLElement);

    expect(screen.getByRole('button', { name: 'Fechar' })).toBeDisabled();
    expect(aoFechar).not.toHaveBeenCalled();
    expect(screen.getByRole('dialog')).toBeInTheDocument();
  });
});
