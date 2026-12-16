import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { PageHeader } from './PageHeader';

describe('PageHeader', () => {
  it('mostra o título como o h1 da página e a descrição', () => {
    render(<PageHeader titulo="Pedidos" descricao="Pedidos criados." />);

    expect(screen.getByRole('heading', { level: 1, name: 'Pedidos' })).toBeInTheDocument();
    expect(screen.getByText('Pedidos criados.')).toBeInTheDocument();
  });

  it('sem descrição, mostra só o título', () => {
    const { container } = render(<PageHeader titulo="Clientes" />);

    expect(container.querySelector('p')).toBeNull();
  });
});
