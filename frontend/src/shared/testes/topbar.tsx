import { type ReactNode, useState } from 'react';

import { LugarDaAcao } from '@/shared/ui/AppShell/lugarDaAcao';

/** O lugar da ação principal da topbar, como a moldura oferece: o AcaoDaPagina da tela desenha nele. */
export function TopbarDeTeste({ children }: { children: ReactNode }) {
  const [lugar, setLugar] = useState<HTMLElement | null>(null);
  return (
    <>
      <div ref={setLugar} role="banner" />
      <LugarDaAcao value={lugar}>{children}</LugarDaAcao>
    </>
  );
}
