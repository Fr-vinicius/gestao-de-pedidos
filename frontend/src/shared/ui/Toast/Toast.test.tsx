import { act, fireEvent, render, screen } from '@testing-library/react';
import { useEffect } from 'react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { aplicarTema } from '@/shared/lib/tema';

import { DURACAO_DO_TOAST_MS, ProvedorDeToasts } from './ProvedorDeToasts';
import { type Toast, useToast } from './useToast';

const capturado: { mostrar: (toast: Toast) => void } = { mostrar: () => {} };

function Captura() {
  const { mostrar } = useToast();
  useEffect(() => {
    capturado.mostrar = mostrar;
  }, [mostrar]);
  return null;
}

function renderizar() {
  render(
    <ProvedorDeToasts>
      <Captura />
    </ProvedorDeToasts>,
  );
}

const mostrar = (toast: Toast) => capturado.mostrar(toast);

beforeEach(() => {
  vi.useFakeTimers();
});

afterEach(() => {
  vi.useRealTimers();
  delete document.documentElement.dataset.theme;
});

describe('toasts', () => {
  it('usa o tema oposto ao da página, para se destacar do conteúdo', () => {
    aplicarTema('dark');
    renderizar();

    act(() => {
      mostrar({ tom: 'neutro', titulo: 'Pedido criado' });
    });
    expect(screen.getByRole('status')).toHaveAttribute('data-theme', 'light');

    act(() => {
      aplicarTema('light');
      mostrar({ tom: 'neutro', titulo: 'Cliente criado' });
    });
    expect(screen.getAllByRole('status')[1]).toHaveAttribute('data-theme', 'dark');
  });

  it('status e sucesso são anunciados com educação; erro, na hora', () => {
    renderizar();

    act(() => {
      mostrar({ tom: 'neutro', titulo: 'Pedido criado' });
      mostrar({ tom: 'erro', titulo: 'Sem conexão com o servidor.' });
    });

    expect(screen.getByRole('status')).toHaveTextContent('Pedido criado');
    expect(screen.getByRole('status')).toHaveAttribute('aria-live', 'polite');
    expect(screen.getByRole('alert')).toHaveTextContent('Sem conexão com o servidor.');
  });

  it('no máximo 3 na tela, o mais novo embaixo', () => {
    renderizar();

    act(() => {
      for (const numero of [1, 2, 3, 4]) {
        mostrar({ tom: 'neutro', titulo: `Aviso ${numero}` });
      }
    });

    expect(screen.getAllByRole('status').map((item) => item.textContent)).toEqual([
      'Aviso 2',
      'Aviso 3',
      'Aviso 4',
    ]);
  });

  it('some em 5 segundos', () => {
    renderizar();
    act(() => mostrar({ tom: 'neutro', titulo: 'Pedido criado' }));

    act(() => vi.advanceTimersByTime(DURACAO_DO_TOAST_MS - 1));
    expect(screen.getByRole('status')).toBeInTheDocument();
    act(() => vi.advanceTimersByTime(1));

    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('pausa com o mouse em cima e retoma o tempo que faltava ao sair', () => {
    renderizar();
    act(() => mostrar({ tom: 'neutro', titulo: 'Pedido criado' }));
    act(() => vi.advanceTimersByTime(3000));

    fireEvent.mouseEnter(screen.getByRole('status'));
    act(() => vi.advanceTimersByTime(10_000));
    expect(screen.getByRole('status')).toBeInTheDocument();

    fireEvent.mouseLeave(screen.getByRole('status'));
    act(() => vi.advanceTimersByTime(1999));
    expect(screen.getByRole('status')).toBeInTheDocument();
    act(() => vi.advanceTimersByTime(1));
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('o aviso de status mostra as duas linhas e, clicado, faz a ação e some', () => {
    const aoClicar = vi.fn();
    renderizar();
    act(() =>
      mostrar({
        tom: 'neutro',
        titulo: 'Pedido #A1B2C3 · Processando',
        descricao: 'Maria Souza · Curso de Excel',
        ponto: 'accent',
        aoClicar,
      }),
    );

    const botao = screen.getByRole('button', { name: /Pedido #A1B2C3 · Processando/ });
    expect(botao).toHaveTextContent('Maria Souza · Curso de Excel');
    fireEvent.click(botao);

    expect(aoClicar).toHaveBeenCalledOnce();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('o botão Fechar aviso tira o aviso na hora', () => {
    renderizar();
    act(() => mostrar({ tom: 'neutro', titulo: 'Pedido criado' }));

    fireEvent.click(screen.getByRole('button', { name: 'Fechar aviso' }));

    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });
});
