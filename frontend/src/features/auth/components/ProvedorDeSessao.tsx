import type { ReactNode } from 'react';

import { ContextoDaSessao, useEstadoDaSessao } from '../hooks/useSessao';

/** Fica dentro do QueryClientProvider: ao perder a sessão, limpa o cache dos dados da conta. */
export function ProvedorDeSessao({ children }: { children: ReactNode }) {
  return <ContextoDaSessao value={useEstadoDaSessao()}>{children}</ContextoDaSessao>;
}
