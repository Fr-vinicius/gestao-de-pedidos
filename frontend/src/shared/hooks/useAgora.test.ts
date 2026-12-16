import { act, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { useAgora } from './useAgora';

beforeEach(() => {
  vi.useFakeTimers();
});

afterEach(() => {
  vi.useRealTimers();
});

describe('useAgora', () => {
  it('renova a hora a cada intervalo', () => {
    vi.setSystemTime(new Date(2026, 11, 17, 14, 0, 0));
    const { result } = renderHook(() => useAgora(30_000));
    expect(result.current.getMinutes()).toBe(0);

    act(() => vi.advanceTimersByTime(60_000));

    expect(result.current.getMinutes()).toBe(1);
  });
});
