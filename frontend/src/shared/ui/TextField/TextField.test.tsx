import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';

import { TextField } from './TextField';

describe('TextField', () => {
  it('liga o rótulo visível ao campo', async () => {
    render(<TextField rotulo="Nome" />);

    const campo = screen.getByLabelText('Nome');
    await userEvent.type(campo, 'Maria Souza');

    expect(campo).toHaveValue('Maria Souza');
  });

  it('obrigatório mostra o asterisco só na tela e avisa o leitor de tela pelo aria-required', () => {
    render(<TextField rotulo="Nome" obrigatorio />);

    const campo = screen.getByRole('textbox', { name: 'Nome' });
    expect(campo).toHaveAttribute('aria-required', 'true');
    expect(screen.getByText('*')).toHaveAttribute('aria-hidden', 'true');
  });

  it('liga a ajuda ao campo', () => {
    render(<TextField rotulo="Senha" type="password" ajuda="De 8 a 128 caracteres." />);

    expect(screen.getByLabelText('Senha')).toHaveAccessibleDescription('De 8 a 128 caracteres.');
  });

  it('com erro, marca o campo como inválido e liga a mensagem a ele', () => {
    render(<TextField rotulo="E-mail" ajuda="Usado para entrar." erro="Campo obrigatório." />);

    const campo = screen.getByRole('textbox', { name: 'E-mail' });
    expect(campo).toHaveAttribute('aria-invalid', 'true');
    expect(campo).toHaveAccessibleDescription('Usado para entrar. Campo obrigatório.');
  });

  it('sem erro, não marca o campo como inválido', () => {
    render(<TextField rotulo="E-mail" />);

    expect(screen.getByRole('textbox')).not.toHaveAttribute('aria-invalid');
  });

  it('senha tem o botão de mostrar e de ocultar, alcançável por Tab', async () => {
    const usuario = userEvent.setup();
    render(<TextField rotulo="Senha" type="password" />);
    const campo = screen.getByLabelText('Senha');
    await usuario.type(campo, 'segredo-123');

    expect(campo).toHaveAttribute('type', 'password');
    await usuario.tab();
    const mostrar = screen.getByRole('button', { name: 'Mostrar senha' });
    expect(mostrar).toHaveFocus();
    expect(mostrar).toHaveAttribute('aria-controls', campo.id);

    await usuario.keyboard('{Enter}');
    expect(campo).toHaveAttribute('type', 'text');
    expect(campo).toHaveValue('segredo-123');

    await usuario.click(screen.getByRole('button', { name: 'Ocultar senha' }));
    expect(campo).toHaveAttribute('type', 'password');
  });

  it('campo comum não tem botão', () => {
    render(<TextField rotulo="Nome" />);

    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });
});
