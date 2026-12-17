import { render, screen, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { PageHeader } from './PageHeader';

describe('PageHeader', () => {
  it('mostra só o título, como o h1 da página, sem legenda embaixo', () => {
    const { container } = render(<PageHeader titulo="Pedidos" />);

    expect(screen.getByRole('heading', { level: 1, name: 'Pedidos' })).toBeInTheDocument();
    expect(container.querySelector('header')).toHaveTextContent(/^Pedidos$/);
    expect(container.querySelector('p')).toBeNull();
  });

  it('a ação da página fica no cabeçalho, depois do título', () => {
    const { container } = render(
      <PageHeader titulo="Pedidos" acao={<button type="button">Novo pedido</button>} />,
    );

    const cabecalho = container.querySelector('header');
    expect(cabecalho).not.toBeNull();
    const botao = within(cabecalho!).getByRole('button', { name: 'Novo pedido' });
    expect(screen.getByRole('heading', { level: 1 }).nextElementSibling).toBe(botao);
  });
});
