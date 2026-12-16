import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { PageHeader } from './PageHeader';

describe('PageHeader', () => {
  it('mostra só o título, como o h1 da página, sem legenda embaixo', () => {
    const { container } = render(<PageHeader titulo="Pedidos" />);

    expect(screen.getByRole('heading', { level: 1, name: 'Pedidos' })).toBeInTheDocument();
    expect(container.querySelector('header')).toHaveTextContent(/^Pedidos$/);
    expect(container.querySelector('p')).toBeNull();
  });
});
