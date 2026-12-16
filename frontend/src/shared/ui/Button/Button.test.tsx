import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Save } from 'lucide-react';
import { describe, expect, it, vi } from 'vitest';

import { Button } from './Button';

describe('Button', () => {
  it('é um botão comum por padrão, para não enviar formulário sem querer', () => {
    render(<Button>Salvar cliente</Button>);

    expect(screen.getByRole('button', { name: 'Salvar cliente' })).toHaveAttribute(
      'type',
      'button',
    );
  });

  it('ativa por clique, Enter e espaço', async () => {
    const aoClicar = vi.fn();
    const usuario = userEvent.setup();
    render(
      <Button icone={Save} onClick={aoClicar}>
        Salvar cliente
      </Button>,
    );

    await usuario.click(screen.getByRole('button'));
    await usuario.tab();
    await usuario.tab({ shift: true });
    expect(screen.getByRole('button')).toHaveFocus();
    await usuario.keyboard('{Enter}');
    await usuario.keyboard(' ');

    expect(aoClicar).toHaveBeenCalledTimes(3);
  });

  it('desativado não responde ao clique', async () => {
    const aoClicar = vi.fn();
    render(
      <Button disabled onClick={aoClicar}>
        Salvar cliente
      </Button>,
    );

    await userEvent.click(screen.getByRole('button'));

    expect(screen.getByRole('button')).toBeDisabled();
    expect(aoClicar).not.toHaveBeenCalled();
  });

  it('carregando fica desativado, ocupado e mostra o texto de quem usa', async () => {
    const aoClicar = vi.fn();
    render(
      <Button carregando onClick={aoClicar} type="submit">
        Criando…
      </Button>,
    );
    const botao = screen.getByRole('button', { name: 'Criando…' });

    await userEvent.click(botao);

    expect(botao).toBeDisabled();
    expect(botao).toHaveAttribute('aria-busy', 'true');
    expect(botao).toHaveAttribute('type', 'submit');
    expect(aoClicar).not.toHaveBeenCalled();
  });

  it('as variantes trocam só o estilo, o botão continua o mesmo', () => {
    render(
      <>
        <Button variante="danger">Descartar pedido</Button>
        <Button variante="outline">Continuar editando</Button>
      </>,
    );

    expect(screen.getByRole('button', { name: 'Descartar pedido' }).className).toMatch(/danger/);
    expect(screen.getByRole('button', { name: 'Continuar editando' }).className).toMatch(/outline/);
  });
});
