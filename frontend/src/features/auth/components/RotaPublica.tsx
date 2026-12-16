import { Navigate, Outlet, useLocation } from 'react-router';

import { Spinner } from '@/shared/ui/Spinner/Spinner';

import { useSessao } from '../hooks/useSessao';
import { destinoDepoisDeEntrar } from '../model/sessao';
import estilos from './Acesso.module.css';
import { FalhaDaSessao } from './FalhaDaSessao';

interface RotaPublicaProps {
  /** Rota inicial do app, para quem entra sem ter tentado abrir outra. */
  inicio: string;
}

/**
 * Login e cadastro. Quem já tem sessão vai para o app; quem acabou de entrar vai para a rota que
 * tentou abrir antes. Enquanto a sessão é recuperada, nem o formulário nem o app aparecem.
 */
export function RotaPublica({ inicio }: RotaPublicaProps) {
  const { estado } = useSessao();
  const local = useLocation();

  switch (estado.tipo) {
    case 'restaurando':
      return (
        <main className={estilos.pagina}>
          <Spinner rotulo="Carregando sessão…" comAtraso />
        </main>
      );
    case 'falha':
      return <FalhaDaSessao erro={estado.erro} />;
    case 'autenticada':
      return <Navigate to={destinoDepoisDeEntrar(local.state, inicio)} replace />;
    case 'anonima':
      return <Outlet />;
  }
}
