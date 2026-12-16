import '@testing-library/jest-dom/vitest';

import { cleanup } from '@testing-library/react';
import { afterEach } from 'vitest';

// Com `globals: false` a Testing Library não encontra o afterEach global e deixa de limpar o DOM sozinha.
afterEach(() => {
  cleanup();
});
