import '@/shared/styles/tokens.css';
import '@/shared/styles/base.css';
import './configurarZod';

import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';

import { aplicarTema, resolverTema } from '@/shared/lib/tema';

import { App } from './App';

// O public/tema.js já aplicou o tema antes do primeiro desenho; aqui vale a regra de tema.ts.
aplicarTema(resolverTema());

const raiz = document.getElementById('root');
if (!raiz) {
  throw new Error('Elemento #root ausente no index.html.');
}

createRoot(raiz).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
