// Inter auto-hospedada (só o subconjunto latino, nos quatro pesos da escala): sem CDN, a CSP do
// Nginx só aceita a própria origem.
import '@fontsource/inter/latin-300.css';
import '@fontsource/inter/latin-400.css';
import '@fontsource/inter/latin-500.css';
import '@fontsource/inter/latin-600.css';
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
