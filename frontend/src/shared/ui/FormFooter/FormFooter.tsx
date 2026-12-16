import type { ReactNode } from 'react';

import estilos from './FormFooter.module.css';

interface FormFooterProps {
  completas: number;
  total: number;
  /** Os botões: Cancelar e a ação principal, nessa ordem. */
  children: ReactNode;
}

/** Rodapé do formulário em seções: quantas estão completas e as ações. Fixo na base no celular. */
export function FormFooter({ completas, total, children }: FormFooterProps) {
  const texto = total === 1 ? 'seção completa' : 'seções completas';
  return (
    <div className={estilos.rodape}>
      <p className={estilos.contagem} aria-live="polite">
        {completas} de {total} {texto}
      </p>
      <div className={estilos.acoes}>{children}</div>
    </div>
  );
}
