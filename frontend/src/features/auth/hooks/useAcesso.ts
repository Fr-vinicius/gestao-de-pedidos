import { useMutation, useQuery } from '@tanstack/react-query';

import { authApi } from '../api/authApi';
import { useSessao } from './useSessao';

export function useEntrar() {
  const { marcarAutenticada } = useSessao();
  return useMutation({ mutationFn: authApi.entrar, onSuccess: marcarAutenticada });
}

export function useCadastrar() {
  const { marcarAutenticada } = useSessao();
  return useMutation({ mutationFn: authApi.cadastrar, onSuccess: marcarAutenticada });
}

export function useSair() {
  const { marcarSaida } = useSessao();
  return useMutation({ mutationFn: authApi.sair, onSuccess: marcarSaida });
}

export function useUsuarioAtual() {
  const { estado } = useSessao();
  return useQuery({
    queryKey: ['auth', 'usuario-atual'],
    queryFn: authApi.obterUsuarioAtual,
    enabled: estado.tipo === 'autenticada',
    staleTime: Infinity,
  });
}
