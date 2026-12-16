import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Moon } from 'lucide-react';
import { describe, expect, it, vi } from 'vitest';

import { IconButton } from './IconButton';

describe('IconButton', () => {
  it('tem nome acessível pelo rótulo, e o ícone fica fora da árvore de acessibilidade', () => {
    const { container } = render(<IconButton rotulo="Usar tema escuro" icone={Moon} />);

    const botao = screen.getByRole('button', { name: 'Usar tema escuro' });
    expect(botao).toHaveAttribute('type', 'button');
    expect(botao).toHaveAttribute('title', 'Usar tema escuro');
    expect(container.querySelector('svg')).toHaveAttribute('aria-hidden', 'true');
  });

  it('ativa por teclado', async () => {
    const aoClicar = vi.fn();
    const usuario = userEvent.setup();
    render(<IconButton rotulo="Usar tema escuro" icone={Moon} onClick={aoClicar} />);

    await usuario.tab();
    expect(screen.getByRole('button')).toHaveFocus();
    await usuario.keyboard('{Enter}');
    await usuario.keyboard(' ');

    expect(aoClicar).toHaveBeenCalledTimes(2);
  });

  it('desativado não responde', async () => {
    const aoClicar = vi.fn();
    render(<IconButton rotulo="Usar tema escuro" icone={Moon} disabled onClick={aoClicar} />);

    await userEvent.click(screen.getByRole('button'));

    expect(aoClicar).not.toHaveBeenCalled();
  });
});
