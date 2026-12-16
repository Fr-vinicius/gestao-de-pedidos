import { describe, expect, it } from 'vitest';

import { gerarChaveDeIdempotencia } from './idempotencia';

describe('gerarChaveDeIdempotencia', () => {
  it('gera um UUID diferente a cada chamada', () => {
    const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/;
    const primeira = gerarChaveDeIdempotencia();

    expect(primeira).toMatch(uuid);
    expect(gerarChaveDeIdempotencia()).not.toBe(primeira);
  });
});
