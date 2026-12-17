import type { ReactNode } from 'react';

import estilos from './FormFooter.module.css';

/** Rodapé do formulário com as ações (Cancelar e a principal, nessa ordem). Fixo na base no celular. */
export function FormFooter({ children }: { children: ReactNode }) {
  return <div className={estilos.rodape}>{children}</div>;
}
