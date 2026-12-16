import { render } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { Skeleton } from './Skeleton';

describe('Skeleton', () => {
  it('é decorativo e ocupa a largura pedida', () => {
    const { container } = render(<Skeleton largura="40%" />);
    const esqueleto = container.firstElementChild;

    expect(esqueleto).toHaveAttribute('aria-hidden', 'true');
    expect(esqueleto).toHaveStyle({ width: '40%' });
  });

  it('ocupa a largura toda por padrão', () => {
    const { container } = render(<Skeleton forma="titulo" />);

    expect(container.firstElementChild).toHaveStyle({ width: '100%' });
  });
});
