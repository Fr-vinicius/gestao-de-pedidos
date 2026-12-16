import '@testing-library/jest-dom/vitest';

import { cleanup } from '@testing-library/react';
import { afterEach } from 'vitest';

import { instalarTelaSimulada, redefinirTela } from './src/shared/testes/tela';

instalarTelaSimulada();

// Com `globals: false` a Testing Library não encontra o afterEach global e deixa de limpar o DOM sozinha.
afterEach(() => {
  cleanup();
  redefinirTela();
});
