import { useQuery } from '@tanstack/react-query';

import { analisesApi } from '../api/analisesApi';

export const CHAVES_DE_ANALISES = {
  status: ['analises', 'status'] as const,
};

/**
 * Se o módulo de perguntas está ligado. Consultado só com o assistente aberto, antes da primeira
 * pergunta: o botão fica em todas as telas e não deve gerar uma chamada a cada navegação.
 */
export function useModuloAtivo(habilitado: boolean) {
  return useQuery({
    queryKey: CHAVES_DE_ANALISES.status,
    queryFn: analisesApi.ativo,
    enabled: habilitado,
  });
}
