import { useQuery } from '@tanstack/react-query';

import { analisesApi } from '../api/analisesApi';

export const CHAVES_DE_ANALISES = {
  status: ['analises', 'status'] as const,
};

/** Se o módulo de perguntas está ligado, consultado ao abrir a tela, antes da primeira pergunta. */
export function useModuloAtivo() {
  return useQuery({
    queryKey: CHAVES_DE_ANALISES.status,
    queryFn: analisesApi.ativo,
  });
}
