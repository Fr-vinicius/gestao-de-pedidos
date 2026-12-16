import { AppShell } from '@/shared/ui/AppShell/AppShell';
import { Skeleton } from '@/shared/ui/Skeleton/Skeleton';

import estilos from './MolduraEmCarregamento.module.css';
import { MARCA, NAVEGACAO } from './navegacao';

/** A moldura vazia enquanto a sessão é recuperada pelo cookie, em vez da tela de login piscando. */
export function MolduraEmCarregamento() {
  return (
    <AppShell marca={MARCA} navegacao={NAVEGACAO} identidade={{ estado: 'carregando' }}>
      <div className={estilos.conteudo} role="status" aria-busy="true">
        <span className="visualmente-oculto">Carregando sessão…</span>
        <Skeleton forma="titulo" largura="30%" />
        <Skeleton largura="60%" />
      </div>
    </AppShell>
  );
}
