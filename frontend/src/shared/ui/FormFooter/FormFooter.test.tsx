import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { Button } from '../Button/Button';
import { FormFooter } from './FormFooter';

describe('FormFooter', () => {
  it('mostra só as ações, sem contagem de seções', () => {
    render(
      <FormFooter>
        <Button variante="outline">Cancelar</Button>
        <Button type="submit">Criar pedido</Button>
      </FormFooter>,
    );

    expect(screen.getByRole('button', { name: 'Cancelar' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Criar pedido' })).toBeInTheDocument();
    expect(screen.queryByText(/seç(ão|ões) completa/)).not.toBeInTheDocument();
  });
});
