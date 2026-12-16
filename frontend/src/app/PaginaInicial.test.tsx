import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { PaginaInicial } from './PaginaInicial';

describe('PaginaInicial', () => {
  it('mostra o título e a descrição do sistema', () => {
    render(<PaginaInicial />);

    expect(screen.getByRole('heading', { level: 1, name: 'Pedidos' })).toBeInTheDocument();
    expect(screen.getByText('Sistema de gestão de pedidos.')).toBeInTheDocument();
  });
});
