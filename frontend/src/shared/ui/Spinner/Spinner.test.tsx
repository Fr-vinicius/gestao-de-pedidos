import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { Spinner } from './Spinner';

describe('Spinner', () => {
  it('com rótulo, anuncia o carregamento ao leitor de tela', () => {
    render(<Spinner rotulo="Carregando sessão…" />);

    expect(screen.getByRole('status')).toHaveTextContent('Carregando sessão…');
  });

  it('sem rótulo, é decorativo', () => {
    const { container } = render(<Spinner />);

    expect(screen.queryByRole('status')).not.toBeInTheDocument();
    expect(container.firstElementChild).toHaveAttribute('aria-hidden', 'true');
  });
});
