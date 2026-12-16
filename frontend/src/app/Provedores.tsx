import { type QueryClient, QueryClientProvider } from '@tanstack/react-query';
import type { ReactNode } from 'react';

import { ProvedorDeSessao } from '@/features/auth';

interface ProvedoresProps {
  clienteDeConsultas: QueryClient;
  children: ReactNode;
}

/** O tema não tem provedor: mora no data-theme do <html> (shared/hooks/useTema). */
export function Provedores({ clienteDeConsultas, children }: ProvedoresProps) {
  return (
    <QueryClientProvider client={clienteDeConsultas}>
      <ProvedorDeSessao>{children}</ProvedorDeSessao>
    </QueryClientProvider>
  );
}
