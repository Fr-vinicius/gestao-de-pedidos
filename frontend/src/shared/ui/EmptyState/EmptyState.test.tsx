import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { Button } from '../Button/Button';
import { EmptyState } from './EmptyState';

describe('EmptyState', () => {
  it('mostra o título, a descrição e a ação', () => {
    render(
      <EmptyState
        titulo="Nenhum pedido ainda."
        descricao="Pedidos novos aparecem aqui assim que são criados."
        acao={<Button>Criar pedido</Button>}
      />,
    );

    expect(screen.getByText('Nenhum pedido ainda.')).toBeInTheDocument();
    expect(screen.getByText(/Pedidos novos aparecem aqui/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Criar pedido' })).toBeInTheDocument();
  });

  it('sem descrição nem ação, só o título', () => {
    const { container } = render(<EmptyState titulo="Nenhum pedido encontrado." />);

    expect(container.querySelectorAll('p')).toHaveLength(1);
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });
});
