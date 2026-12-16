import { setupServer } from 'msw/node';
import { afterAll, afterEach, beforeAll } from 'vitest';

/** API simulada dos testes. Só existe aqui: fora dos testes a tela fala com a API de verdade. */
export const servidor = setupServer();

/** Liga a API simulada no arquivo de teste. Requisição sem handler falha o teste. */
export function usarServidorDeTeste(): void {
  beforeAll(() => servidor.listen({ onUnhandledFrame: 'error' }));
  afterEach(() => servidor.resetHandlers());
  afterAll(() => servidor.close());
}
