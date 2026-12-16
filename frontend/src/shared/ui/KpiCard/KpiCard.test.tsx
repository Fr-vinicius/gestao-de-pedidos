import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import { KpiCard } from './KpiCard';

describe('KpiCard', () => {
  it('é um botão de alternar com o rótulo e o número', async () => {
    const aoEscolher = vi.fn();
    render(
      <KpiCard rotulo="Pendentes" valor="1.204" selecionado={false} aoEscolher={aoEscolher} />,
    );
    const card = screen.getByRole('button', { name: 'Pendentes 1.204' });

    expect(card).toHaveAttribute('aria-pressed', 'false');
    await userEvent.click(card);
    card.focus();
    await userEvent.keyboard('{Enter}');

    expect(aoEscolher).toHaveBeenCalledTimes(2);
  });

  it('marca o card do filtro aplicado', () => {
    render(<KpiCard rotulo="Total" valor="12" selecionado aoEscolher={() => {}} />);

    expect(screen.getByRole('button', { name: 'Total 12' })).toHaveAttribute(
      'aria-pressed',
      'true',
    );
  });

  it('carregando, mostra o esqueleto no lugar do número', () => {
    const { container } = render(
      <KpiCard rotulo="Total" valor={null} selecionado={false} aoEscolher={() => {}} />,
    );

    expect(screen.getByRole('button', { name: 'Total' })).toBeInTheDocument();
    expect(container.querySelector('[aria-hidden="true"]')).toBeInTheDocument();
  });
});
