import { act, fireEvent, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { DetailPanel, type NavegacaoDoPainel } from './DetailPanel';

function abrir(navegacao?: NavegacaoDoPainel) {
  const aoFechar = vi.fn();
  render(
    <DetailPanel titulo={<h2>Pedido #A1B2C3</h2>} aoFechar={aoFechar} navegacao={navegacao}>
      <a href="#dados">Dados</a>
    </DetailPanel>,
  );
  return { aoFechar };
}

const navegacao = (anterior: (() => void) | null, proximo: (() => void) | null) => ({
  anterior,
  proximo,
  rotuloAnterior: 'Pedido anterior',
  rotuloProximo: 'Próximo pedido',
});

afterEach(() => {
  vi.useRealTimers();
  vi.restoreAllMocks();
});

describe('DetailPanel', () => {
  it('é um diálogo modal com o topo como nome e recebe o foco ao abrir', () => {
    abrir();
    const painel = screen.getByRole('dialog', { name: 'Pedido #A1B2C3' });

    expect(painel).toHaveAttribute('aria-modal', 'true');
    expect(painel).toHaveFocus();
  });

  it('Esc fecha', async () => {
    const { aoFechar } = abrir();

    await userEvent.keyboard('{Escape}');

    expect(aoFechar).toHaveBeenCalledOnce();
  });

  it('o botão Fechar fecha, uma vez só mesmo com Esc logo depois', async () => {
    const { aoFechar } = abrir();

    await userEvent.click(screen.getByRole('button', { name: 'Fechar' }));
    await userEvent.keyboard('{Escape}');

    expect(aoFechar).toHaveBeenCalledOnce();
  });

  it('com animação, sai primeiro e só avisa que fechou quando a saída termina', () => {
    vi.useFakeTimers();
    const estiloReal = window.getComputedStyle.bind(window);
    vi.spyOn(window, 'getComputedStyle').mockImplementation((elemento) => {
      const estilo = estiloReal(elemento);
      Object.defineProperty(estilo, 'animationDuration', { value: '0.18s' });
      return estilo;
    });
    const { aoFechar } = abrir();

    fireEvent.click(screen.getByRole('button', { name: 'Fechar' }));

    expect(screen.getByRole('dialog').parentElement).toHaveAttribute('data-saindo', 'true');
    act(() => vi.advanceTimersByTime(170));
    expect(aoFechar).not.toHaveBeenCalled();
    act(() => vi.advanceTimersByTime(10));
    expect(aoFechar).toHaveBeenCalledOnce();
  });

  it('o clique fora fecha, e o clique dentro não', async () => {
    const { aoFechar } = abrir();

    await userEvent.click(screen.getByRole('dialog'));
    expect(aoFechar).not.toHaveBeenCalled();
    await userEvent.click(screen.getByRole('dialog').parentElement as HTMLElement);

    expect(aoFechar).toHaveBeenCalledOnce();
  });

  it('as setas trocam de item, e o botão do lado sem item fica desativado', async () => {
    const proximo = vi.fn();
    abrir(navegacao(null, proximo));

    await userEvent.keyboard('{ArrowDown}');
    await userEvent.keyboard('{ArrowUp}');

    expect(proximo).toHaveBeenCalledOnce();
    expect(screen.getByRole('button', { name: 'Pedido anterior' })).toBeDisabled();
    await userEvent.click(screen.getByRole('button', { name: 'Próximo pedido' }));
    expect(proximo).toHaveBeenCalledTimes(2);
  });

  it('prende o Tab dentro do painel', async () => {
    abrir(
      navegacao(
        () => {},
        () => {},
      ),
    );
    const usuario = userEvent.setup();

    await usuario.tab();
    expect(screen.getByRole('button', { name: 'Pedido anterior' })).toHaveFocus();
    await usuario.tab();
    await usuario.tab();
    await usuario.tab();
    expect(screen.getByRole('link', { name: 'Dados' })).toHaveFocus();
    await usuario.tab();
    expect(screen.getByRole('button', { name: 'Pedido anterior' })).toHaveFocus();
    await usuario.tab({ shift: true });
    expect(screen.getByRole('link', { name: 'Dados' })).toHaveFocus();
  });
});
