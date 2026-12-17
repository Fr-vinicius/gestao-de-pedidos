import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { FormSection } from './FormSection';

describe('FormSection', () => {
  it('mostra só os campos, sem título nem indicador de seção completa', () => {
    const { container } = render(
      <FormSection>
        <input aria-label="Cliente" />
      </FormSection>,
    );

    expect(screen.getByRole('textbox', { name: 'Cliente' })).toBeInTheDocument();
    expect(screen.queryByRole('heading')).not.toBeInTheDocument();
    expect(container).toHaveTextContent(/^$/);
  });
});
