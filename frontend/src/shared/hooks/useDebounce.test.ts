import { act, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { ESPERA_DA_BUSCA_MS, useDebounce } from './useDebounce';

beforeEach(() => {
  vi.useFakeTimers();
});

afterEach(() => {
  vi.useRealTimers();
});

describe('useDebounce', () => {
  it('espera 500 ms sem mudança, por padrão, antes de entregar o valor novo', () => {
    expect(ESPERA_DA_BUSCA_MS).toBe(500);
    const { result, rerender } = renderHook(({ valor }) => useDebounce(valor), {
      initialProps: { valor: 'ma' },
    });

    rerender({ valor: 'mar' });
    act(() => vi.advanceTimersByTime(400));
    rerender({ valor: 'mari' });
    act(() => vi.advanceTimersByTime(400));
    expect(result.current).toBe('ma');

    act(() => vi.advanceTimersByTime(100));
    expect(result.current).toBe('mari');
  });
});
