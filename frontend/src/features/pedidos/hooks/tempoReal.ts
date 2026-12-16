import { createContext, useContext } from 'react';

/**
 * conectando: abrindo o stream pela primeira vez. aberto: as mudanças chegam pelo stream.
 * pausado: o stream caiu, e a tela consulta a API a cada 3 segundos até ele voltar.
 */
export type SituacaoDoTempoReal = 'conectando' | 'aberto' | 'pausado';

export const INTERVALO_DE_CONSULTA_MS = 3000;

export const ContextoDoTempoReal = createContext<SituacaoDoTempoReal | null>(null);

export function useSituacaoDoTempoReal(): SituacaoDoTempoReal {
  const situacao = useContext(ContextoDoTempoReal);
  if (!situacao) {
    throw new Error('useSituacaoDoTempoReal precisa estar dentro do TempoRealDePedidos.');
  }
  return situacao;
}

/** Com o tempo real pausado, as consultas da tela se repetem a cada 3 segundos. */
export function useIntervaloDeConsulta(): number | false {
  return useSituacaoDoTempoReal() === 'pausado' ? INTERVALO_DE_CONSULTA_MS : false;
}
