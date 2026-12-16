import { type ReactNode, use } from 'react';
import { createPortal } from 'react-dom';

import { LugarDaAcao } from './lugarDaAcao';

/**
 * A ação principal da página (um botão primário), desenhada na topbar da moldura. A página a
 * declara junto do próprio conteúdo, onde estão os dados e os hooks de que a ação precisa.
 */
export function AcaoDaPagina({ children }: { children: ReactNode }) {
  const lugar = use(LugarDaAcao);
  return lugar ? createPortal(children, lugar) : null;
}
