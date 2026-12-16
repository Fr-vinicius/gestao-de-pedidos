import { act, renderHook } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { simularLarguraDaTela } from '@/shared/testes/tela';

import { useMediaQuery } from './useMediaQuery';

describe('useMediaQuery', () => {
  it('diz se a consulta vale e acompanha a mudança de largura', () => {
    simularLarguraDaTela(390);
    const { result } = renderHook(() => useMediaQuery('(min-width: 768px)'));
    expect(result.current).toBe(false);

    act(() => simularLarguraDaTela(1024));
    expect(result.current).toBe(true);

    act(() => simularLarguraDaTela(767));
    expect(result.current).toBe(false);
  });
});
