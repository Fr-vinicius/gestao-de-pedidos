import { useQueryClient } from '@tanstack/react-query';
import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';

import { ErroDaApi } from '@/shared/model/erroDaApi';

import { authApi } from '../api/authApi';
import type { EstadoDaSessao } from '../model/sessao';

export interface ValorDaSessao {
  estado: EstadoDaSessao;
  marcarAutenticada: () => void;
  marcarSaida: () => void;
  tentarRestaurar: () => void;
}

export const ContextoDaSessao = createContext<ValorDaSessao | null>(null);

export function useSessao(): ValorDaSessao {
  const valor = useContext(ContextoDaSessao);
  if (!valor) {
    throw new Error('useSessao precisa estar dentro do ProvedorDeSessao.');
  }
  return valor;
}

function restaurar(definir: (estado: EstadoDaSessao) => void): void {
  authApi.restaurar().then(
    () => definir({ tipo: 'autenticada' }),
    (erro: unknown) =>
      definir(
        erro instanceof ErroDaApi && erro.status === 401
          ? { tipo: 'anonima', motivo: 'sem-sessao' }
          : { tipo: 'falha', erro },
      ),
  );
}

/** Estado da sessão da aba. Ao montar, recupera a sessão pelo cookie antes de decidir login ou app. */
export function useEstadoDaSessao(): ValorDaSessao {
  const queryClient = useQueryClient();
  const [estado, setEstado] = useState<EstadoDaSessao>({ tipo: 'restaurando' });

  useEffect(() => {
    restaurar(setEstado);
  }, []);

  // Renovação recusada no meio do uso: os dados da conta saem do cache e a tela volta ao login.
  useEffect(
    () =>
      authApi.aoPerderSessao(() => {
        queryClient.clear();
        setEstado((atual) =>
          atual.tipo === 'autenticada' ? { tipo: 'anonima', motivo: 'expirada' } : atual,
        );
      }),
    [queryClient],
  );

  const marcarAutenticada = useCallback(() => setEstado({ tipo: 'autenticada' }), []);

  const marcarSaida = useCallback(() => {
    queryClient.clear();
    setEstado({ tipo: 'anonima', motivo: 'saiu' });
  }, [queryClient]);

  const tentarRestaurar = useCallback(() => {
    setEstado({ tipo: 'restaurando' });
    restaurar(setEstado);
  }, []);

  return useMemo(
    () => ({ estado, marcarAutenticada, marcarSaida, tentarRestaurar }),
    [estado, marcarAutenticada, marcarSaida, tentarRestaurar],
  );
}
