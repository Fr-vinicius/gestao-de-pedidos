import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';

import { SearchInput } from './SearchInput';

function Controlado({ aoMudar }: { aoMudar: (valor: string) => void }) {
  const [valor, setValor] = useState('');
  return (
    <SearchInput
      rotulo="Buscar pedidos"
      placeholder="Cliente ou produto"
      valor={valor}
      aoMudar={(novo) => {
        setValor(novo);
        aoMudar(novo);
      }}
    />
  );
}

describe('SearchInput', () => {
  it('é um campo de busca com nome acessível e avisa cada mudança', async () => {
    const aoMudar = vi.fn();
    render(<Controlado aoMudar={aoMudar} />);

    await userEvent.type(screen.getByRole('searchbox', { name: 'Buscar pedidos' }), 'ma');

    expect(aoMudar.mock.calls).toEqual([['m'], ['ma']]);
  });

  it('o botão de limpar só aparece com texto, limpa e devolve o foco ao campo', async () => {
    const aoMudar = vi.fn();
    render(<Controlado aoMudar={aoMudar} />);
    expect(screen.queryByRole('button', { name: 'Limpar busca' })).not.toBeInTheDocument();
    const campo = screen.getByRole('searchbox');

    await userEvent.type(campo, 'maria');
    await userEvent.click(screen.getByRole('button', { name: 'Limpar busca' }));

    expect(campo).toHaveValue('');
    expect(campo).toHaveFocus();
    expect(aoMudar).toHaveBeenLastCalledWith('');
  });

  it('corta o texto em 120 caracteres', async () => {
    render(<Controlado aoMudar={() => {}} />);
    const campo = screen.getByRole('searchbox');

    await userEvent.click(campo);
    await userEvent.paste('a'.repeat(130));

    expect(campo).toHaveValue('a'.repeat(120));
  });
});
