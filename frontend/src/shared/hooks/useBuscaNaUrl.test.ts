import { act, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { useBuscaNaUrl } from './useBuscaNaUrl';

beforeEach(() => {
  vi.useFakeTimers();
});

afterEach(() => {
  vi.useRealTimers();
});

describe('useBuscaNaUrl', () => {
  it('o texto muda na hora e só é enviado, sem espaços nas pontas, depois de 500 ms parado', () => {
    const enviar = vi.fn();
    const { result } = renderHook(() => useBuscaNaUrl('', enviar));

    act(() => result.current.buscar('ma'));
    act(() => vi.advanceTimersByTime(400));
    act(() => result.current.buscar('maria '));
    act(() => vi.advanceTimersByTime(499));

    expect(result.current.texto).toBe('maria ');
    expect(enviar).not.toHaveBeenCalled();
    act(() => vi.advanceTimersByTime(1));
    expect(enviar).toHaveBeenCalledExactlyOnceWith('maria');
  });

  it('a busca da URL mudada por fora (voltar, limpar) atualiza o campo', () => {
    const { result, rerender } = renderHook(({ busca }) => useBuscaNaUrl(busca, vi.fn()), {
      initialProps: { busca: 'maria' },
    });
    expect(result.current.texto).toBe('maria');

    rerender({ busca: '' });

    expect(result.current.texto).toBe('');
  });

  it('desmontado antes da espera, nada é enviado', () => {
    const enviar = vi.fn();
    const { result, unmount } = renderHook(() => useBuscaNaUrl('', enviar));

    act(() => result.current.buscar('ana'));
    unmount();
    act(() => vi.advanceTimersByTime(1000));

    expect(enviar).not.toHaveBeenCalled();
  });
});
