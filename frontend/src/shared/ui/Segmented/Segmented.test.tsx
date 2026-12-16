import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Moon, Sun } from 'lucide-react';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';

import { type OpcaoDoSegmented, Segmented } from './Segmented';

type Tamanho = 'p' | 'm' | 'g';

const OPCOES: OpcaoDoSegmented<Tamanho>[] = [
  { valor: 'p', rotulo: 'Pequeno', icone: Sun },
  { valor: 'm', rotulo: 'Médio', icone: Moon },
  { valor: 'g', rotulo: 'Grande' },
];

function Controlado({ aoMudar }: { aoMudar?: (valor: Tamanho) => void }) {
  const [valor, setValor] = useState<Tamanho>('p');
  return (
    <>
      <button type="button">Antes</button>
      <Segmented
        rotulo="Tamanho"
        opcoes={OPCOES}
        valor={valor}
        aoMudar={(novo) => {
          setValor(novo);
          aoMudar?.(novo);
        }}
      />
      <button type="button">Depois</button>
    </>
  );
}

describe('Segmented', () => {
  it('é um grupo de rádios com nome, e marca a opção atual', () => {
    const { container } = render(<Controlado />);

    const grupo = screen.getByRole('radiogroup', { name: 'Tamanho' });
    expect(grupo).toBeInTheDocument();
    expect(screen.getByRole('radio', { name: 'Pequeno' })).toBeChecked();
    expect(screen.getByRole('radio', { name: 'Médio' })).not.toBeChecked();
    expect(container.querySelectorAll('svg[aria-hidden="true"]')).toHaveLength(2);
  });

  it('troca a opção pelo clique e avisa o novo valor', async () => {
    const aoMudar = vi.fn();
    render(<Controlado aoMudar={aoMudar} />);

    await userEvent.click(screen.getByText('Grande'));

    expect(screen.getByRole('radio', { name: 'Grande' })).toBeChecked();
    expect(aoMudar).toHaveBeenCalledExactlyOnceWith('g');
  });

  it('as setas trocam a opção, voltando ao começo depois da última', async () => {
    const aoMudar = vi.fn();
    const usuario = userEvent.setup();
    render(<Controlado aoMudar={aoMudar} />);

    screen.getByRole('radio', { name: 'Pequeno' }).focus();
    await usuario.keyboard('{ArrowRight}');
    expect(screen.getByRole('radio', { name: 'Médio' })).toBeChecked();
    expect(screen.getByRole('radio', { name: 'Médio' })).toHaveFocus();

    await usuario.keyboard('{ArrowDown}{ArrowRight}');
    expect(screen.getByRole('radio', { name: 'Pequeno' })).toBeChecked();

    await usuario.keyboard('{ArrowLeft}');
    expect(screen.getByRole('radio', { name: 'Grande' })).toBeChecked();
    expect(aoMudar.mock.calls).toEqual([['m'], ['g'], ['p'], ['g']]);
  });

  it('o Tab entra pela opção marcada e sai do grupo de uma vez', async () => {
    const usuario = userEvent.setup();
    render(<Controlado />);
    await usuario.click(screen.getByText('Médio'));
    screen.getByRole('button', { name: 'Antes' }).focus();

    await usuario.tab();
    expect(screen.getByRole('radio', { name: 'Médio' })).toHaveFocus();

    await usuario.tab();
    expect(screen.getByRole('button', { name: 'Depois' })).toHaveFocus();

    await usuario.tab({ shift: true });
    expect(screen.getByRole('radio', { name: 'Médio' })).toHaveFocus();
  });
});
