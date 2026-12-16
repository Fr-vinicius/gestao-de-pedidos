import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { Button } from '../Button/Button';
import { FormFooter } from './FormFooter';

describe('FormFooter', () => {
  it('conta as seções completas e mostra as ações', () => {
    render(
      <FormFooter completas={1} total={2}>
        <Button variante="outline">Cancelar</Button>
        <Button type="submit">Criar pedido</Button>
      </FormFooter>,
    );

    expect(screen.getByText('1 de 2 seções completas')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Cancelar' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Criar pedido' })).toBeInTheDocument();
  });

  it('anuncia a contagem quando ela muda', () => {
    render(
      <FormFooter completas={1} total={1}>
        <span />
      </FormFooter>,
    );

    expect(screen.getByText('1 de 1 seção completa')).toHaveAttribute('aria-live', 'polite');
  });
});
