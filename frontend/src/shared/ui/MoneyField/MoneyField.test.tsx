import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';

import { MoneyField } from './MoneyField';

function Controlado({
  inicial = null,
  aoMudar = () => {},
  erro,
}: {
  inicial?: number | null;
  aoMudar?: (v: number | null) => void;
  erro?: string;
}) {
  const [valor, setValor] = useState<number | null>(inicial);
  return (
    <MoneyField
      rotulo="Valor"
      obrigatorio
      ajuda="Preço de cadastro: R$ 249,90."
      erro={erro}
      valor={valor}
      aoMudar={(novo) => {
        setValor(novo);
        aoMudar(novo);
      }}
    />
  );
}

describe('MoneyField', () => {
  it('os dígitos entram como centavos e o valor sai como número', async () => {
    const aoMudar = vi.fn();
    render(<Controlado aoMudar={aoMudar} />);
    const campo = screen.getByRole('textbox', { name: 'Valor' });

    await userEvent.type(campo, '24990');

    expect(campo).toHaveValue('249,90');
    expect(aoMudar).toHaveBeenLastCalledWith(249.9);
    expect(campo).toHaveAttribute('inputmode', 'numeric');
  });

  it('ignora letras e põe o separador de milhar', async () => {
    render(<Controlado />);
    const campo = screen.getByRole('textbox', { name: 'Valor' });

    await userEvent.type(campo, '1a2b3456');

    expect(campo).toHaveValue('1.234,56');
  });

  it('cola valor em pt-BR e com ponto decimal', async () => {
    const aoMudar = vi.fn();
    render(<Controlado aoMudar={aoMudar} />);
    const campo = screen.getByRole('textbox', { name: 'Valor' });

    await userEvent.click(campo);
    await userEvent.paste('1.234,56');
    expect(campo).toHaveValue('1.234,56');

    await userEvent.clear(campo);
    await userEvent.paste('1234.56');
    expect(campo).toHaveValue('1.234,56');
    expect(aoMudar).toHaveBeenLastCalledWith(1234.56);
  });

  it('colar casas demais mantém o valor, sem arredondar', async () => {
    const aoMudar = vi.fn();
    render(<Controlado aoMudar={aoMudar} />);

    await userEvent.click(screen.getByRole('textbox'));
    await userEvent.paste('12,345');

    expect(aoMudar).toHaveBeenLastCalledWith(12.345);
    expect(screen.getByRole('textbox')).toHaveValue('12,345');
  });

  it('apagar tudo deixa o valor nulo', async () => {
    const aoMudar = vi.fn();
    render(<Controlado inicial={249.9} aoMudar={aoMudar} />);

    await userEvent.clear(screen.getByRole('textbox'));

    expect(aoMudar).toHaveBeenLastCalledWith(null);
    expect(screen.getByRole('textbox')).toHaveValue('');
  });

  it('não passa de 12 dígitos', async () => {
    render(<Controlado />);
    const campo = screen.getByRole('textbox');

    await userEvent.type(campo, '9999999999999');

    expect(campo).toHaveValue('9.999.999.999,99');
  });

  it('ajuda e erro ficam ligados ao campo', () => {
    render(<Controlado erro="Valor deve ser maior que zero." />);
    const campo = screen.getByRole('textbox', { name: 'Valor' });

    expect(campo).toHaveAttribute('aria-invalid', 'true');
    expect(campo).toHaveAccessibleDescription(
      'Preço de cadastro: R$ 249,90. Valor deve ser maior que zero.',
    );
  });
});
