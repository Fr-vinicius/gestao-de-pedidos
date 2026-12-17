import type { ReactNode } from 'react';

import estilos from './FormSection.module.css';

/** Os campos do formulário, um embaixo do outro; a partir de 1200px, lado a lado. */
export function FormSection({ children }: { children: ReactNode }) {
  return <div className={estilos.campos}>{children}</div>;
}
