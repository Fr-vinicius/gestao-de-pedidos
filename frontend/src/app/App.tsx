import { QueryClient } from '@tanstack/react-query';
import { createBrowserRouter } from 'react-router';
import { RouterProvider } from 'react-router/dom';

import { ErroDaApi } from '@/shared/model/erroDaApi';

import { Provedores } from './Provedores';
import { rotas } from './rotas';

// Erro 4xx é resposta definitiva da API (sessão, validação, não encontrado): repetir não muda nada.
// Falta de conexão e erro do servidor ganham mais uma tentativa.
const clienteDeConsultas = new QueryClient({
  defaultOptions: {
    queries: {
      retry: (falhas, erro) =>
        falhas < 1 && !(erro instanceof ErroDaApi && erro.status >= 400 && erro.status < 500),
    },
  },
});

const router = createBrowserRouter(rotas);

export function App() {
  return (
    <Provedores clienteDeConsultas={clienteDeConsultas}>
      <RouterProvider router={router} />
    </Provedores>
  );
}
