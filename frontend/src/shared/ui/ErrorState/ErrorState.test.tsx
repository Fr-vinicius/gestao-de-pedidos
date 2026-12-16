import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import { ErrorState } from './ErrorState';

describe('ErrorState', () => {
  it('anuncia o erro e oferece tentar novamente', async () => {
    const aoTentarDeNovo = vi.fn();
    render(<ErrorState mensagem="Sem conexão com o servidor." aoTentarDeNovo={aoTentarDeNovo} />);

    expect(screen.getByRole('alert')).toHaveTextContent('Sem conexão com o servidor.');
    await userEvent.click(screen.getByRole('button', { name: 'Tentar novamente' }));

    expect(aoTentarDeNovo).toHaveBeenCalledOnce();
  });

  it('enquanto tenta, o botão fica ocupado com o texto no gerúndio', () => {
    render(<ErrorState mensagem="Erro." aoTentarDeNovo={() => {}} tentando />);

    expect(screen.getByRole('button', { name: 'Tentando…' })).toBeDisabled();
  });

  it('erro definitivo não oferece tentar de novo', () => {
    render(<ErrorState mensagem="Pedido não encontrado." />);

    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });
});
