import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { FormSection } from './FormSection';

describe('FormSection', () => {
  it('é uma região com o título como nome e os campos, sem texto embaixo do título', () => {
    render(
      <FormSection titulo="Cliente" completa={false}>
        <input aria-label="Cliente" />
      </FormSection>,
    );

    const secao = screen.getByRole('region', { name: 'Cliente' });
    expect(screen.getByRole('textbox', { name: 'Cliente' })).toBeInTheDocument();
    expect(secao.querySelector('p')).toBeNull();
    expect(secao).toHaveTextContent(/^Cliente$/);
  });

  it('o ponto fica apagado na seção incompleta', () => {
    const { container } = render(
      <FormSection titulo="Cliente" completa={false}>
        <span />
      </FormSection>,
    );

    expect(container.querySelector('[aria-hidden="true"]')).toBeInTheDocument();
    expect(container.querySelector('[data-completa]')).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Cliente' })).toBeInTheDocument();
  });

  it('o ponto acende e a seção diz que está completa', () => {
    const { container } = render(
      <FormSection titulo="Cliente" completa>
        <span />
      </FormSection>,
    );

    expect(container.querySelector('[data-completa]')).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Cliente (completa)' })).toBeInTheDocument();
  });
});
