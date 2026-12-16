import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import { AcoesDaLinha } from './AcoesDaLinha';

describe('AcoesDaLinha', () => {
  it('os dois botões levam o nome do item no nome acessível e chamam cada um a sua ação', async () => {
    const aoEditar = vi.fn();
    const aoExcluir = vi.fn();
    render(<AcoesDaLinha nome="Maria Souza" aoEditar={aoEditar} aoExcluir={aoExcluir} />);

    await userEvent.click(screen.getByRole('button', { name: 'Editar Maria Souza' }));
    await userEvent.click(screen.getByRole('button', { name: 'Excluir Maria Souza' }));

    expect(aoEditar).toHaveBeenCalledOnce();
    expect(aoExcluir).toHaveBeenCalledOnce();
  });

  it('alcançados pelo Tab, na ordem Editar e Excluir', async () => {
    render(<AcoesDaLinha nome="Ana" aoEditar={vi.fn()} aoExcluir={vi.fn()} />);
    const usuario = userEvent.setup();

    await usuario.tab();
    expect(screen.getByRole('button', { name: 'Editar Ana' })).toHaveFocus();
    await usuario.tab();
    expect(screen.getByRole('button', { name: 'Excluir Ana' })).toHaveFocus();
  });
});
