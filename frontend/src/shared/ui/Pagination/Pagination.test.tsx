import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import { Pagination } from './Pagination';

describe('Pagination', () => {
  it('mostra o intervalo, a página e o total com separador de milhar', () => {
    render(<Pagination pagina={2} tamanho={20} total={1054} aoMudar={() => {}} />);

    expect(screen.getByRole('navigation', { name: 'Paginação' })).toHaveTextContent(
      '21–40 de 1.054',
    );
    expect(screen.getByText('Página 2 de 53')).toBeInTheDocument();
  });

  it('os botões levam à página anterior e à seguinte', async () => {
    const aoMudar = vi.fn();
    render(<Pagination pagina={2} tamanho={20} total={54} aoMudar={aoMudar} />);

    await userEvent.click(screen.getByRole('button', { name: 'Ir para a página anterior' }));
    await userEvent.click(screen.getByRole('button', { name: 'Ir para a próxima página' }));

    expect(aoMudar.mock.calls).toEqual([[1], [3]]);
  });

  it('na primeira e na última página, o botão do lado sem página fica desativado', () => {
    const { rerender } = render(
      <Pagination pagina={1} tamanho={20} total={54} aoMudar={() => {}} />,
    );
    expect(screen.getByRole('button', { name: 'Ir para a página anterior' })).toBeDisabled();

    rerender(<Pagination pagina={3} tamanho={20} total={54} aoMudar={() => {}} />);
    expect(screen.getByRole('button', { name: 'Ir para a próxima página' })).toBeDisabled();
    expect(screen.getByText('41–54 de 54')).toBeInTheDocument();
  });

  it('lista vazia mostra zero e uma página só', () => {
    render(<Pagination pagina={1} tamanho={20} total={0} aoMudar={() => {}} />);

    expect(screen.getByText('0–0 de 0')).toBeInTheDocument();
    expect(screen.getByText('Página 1 de 1')).toBeInTheDocument();
  });
});
