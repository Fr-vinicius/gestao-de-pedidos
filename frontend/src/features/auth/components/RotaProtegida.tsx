import type { ReactNode } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router';

import { useSessao } from '../hooks/useSessao';
import { FalhaDaSessao } from './FalhaDaSessao';

interface RotaProtegidaProps {
  /** Caminho da tela de login. */
  entrada: string;
  /** O que aparece enquanto a sessão é recuperada: a moldura, e não o login piscando. */
  emCarregamento: ReactNode;
}

export function RotaProtegida({ entrada, emCarregamento }: RotaProtegidaProps) {
  const { estado } = useSessao();
  const local = useLocation();

  switch (estado.tipo) {
    case 'restaurando':
      return emCarregamento;
    case 'falha':
      return <FalhaDaSessao erro={estado.erro} />;
    case 'anonima':
      // Quem saiu por vontade própria não volta para a última tela ao entrar de novo.
      return (
        <Navigate
          to={entrada}
          replace
          state={estado.motivo === 'saiu' ? undefined : { de: `${local.pathname}${local.search}` }}
        />
      );
    case 'autenticada':
      return <Outlet />;
  }
}
