import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render } from '@testing-library/react';
import { createMemoryRouter, type RouteObject, RouterProvider } from 'react-router';

import { ProvedorDeToasts } from '@/shared/ui/Toast/ProvedorDeToasts';

/** Renderiza rotas com o que o app põe em volta delas: consultas, toasts e o roteador em memória. */
export function renderizarRotas(rotas: RouteObject[], caminho: string) {
  const router = createMemoryRouter(rotas, { initialEntries: [caminho] });
  const clienteDeConsultas = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  const tela = render(
    <QueryClientProvider client={clienteDeConsultas}>
      <ProvedorDeToasts>
        <RouterProvider router={router} />
      </ProvedorDeToasts>
    </QueryClientProvider>,
  );
  return { ...tela, router, clienteDeConsultas };
}
