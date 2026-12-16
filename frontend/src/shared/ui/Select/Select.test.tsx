import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import { Select } from './Select';

const OPCOES = [
  { valor: '', rotulo: 'Todos os status' },
  { valor: 'Pendente', rotulo: 'Pendente' },
  { valor: 'Finalizado', rotulo: 'Finalizado' },
] as const;

describe('Select', () => {
  it('tem o rótulo como nome, mostra a opção atual e avisa a escolhida', async () => {
    const aoMudar = vi.fn();
    render(<Select rotulo="Status" opcoes={OPCOES} valor="" aoMudar={aoMudar} />);
    const select = screen.getByRole('combobox', { name: 'Status' });

    expect(select).toHaveValue('');
    await userEvent.selectOptions(select, 'Finalizado');

    expect(aoMudar).toHaveBeenCalledExactlyOnceWith('Finalizado');
  });

  it('o rótulo oculto continua sendo o nome acessível', () => {
    render(
      <Select rotulo="Status" rotuloOculto opcoes={OPCOES} valor="Pendente" aoMudar={() => {}} />,
    );

    expect(screen.getByRole('combobox', { name: 'Status' })).toHaveValue('Pendente');
    expect(screen.getByText('Status')).toHaveClass('visualmente-oculto');
  });

  it('a seta é decorativa', () => {
    const { container } = render(
      <Select rotulo="Status" opcoes={OPCOES} valor="" aoMudar={() => {}} />,
    );

    expect(container.querySelector('svg')).toHaveAttribute('aria-hidden', 'true');
  });
});
