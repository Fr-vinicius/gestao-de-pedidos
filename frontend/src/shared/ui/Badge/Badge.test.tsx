import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { Badge } from './Badge';

describe('Badge', () => {
  it('mostra o texto, que é o que informa', () => {
    render(<Badge tom="accent">Processando</Badge>);

    expect(screen.getByText('Processando')).toBeInTheDocument();
  });

  it('o ponto é decorativo e pode pulsar', () => {
    const { container } = render(
      <Badge tom="accent" ponto pulsando>
        Processando
      </Badge>,
    );
    const ponto = container.querySelector('[aria-hidden="true"]');

    expect(ponto).toBeInTheDocument();
    expect(ponto).toHaveAttribute('data-pulsando', 'true');
  });

  it('sem ponto pedido, não desenha o ponto', () => {
    const { container } = render(<Badge tom="success">Finalizado</Badge>);

    expect(container.querySelector('[aria-hidden="true"]')).not.toBeInTheDocument();
  });
});
