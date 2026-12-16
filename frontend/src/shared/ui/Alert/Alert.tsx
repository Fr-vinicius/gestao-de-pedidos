import { CircleAlert, TriangleAlert } from 'lucide-react';
import type { ReactNode } from 'react';

import estilos from './Alert.module.css';

type Tom = 'danger' | 'warning';

const icones = { danger: CircleAlert, warning: TriangleAlert } as const;

interface AlertProps {
  tom: Tom;
  children: ReactNode;
}

/** Aviso dentro da página. O de erro é anunciado na hora (role="alert"); o de atenção, com educação. */
export function Alert({ tom, children }: AlertProps) {
  const Icone = icones[tom];
  return (
    <div
      className={`${estilos.alerta} ${estilos[tom]}`}
      role={tom === 'danger' ? 'alert' : 'status'}
    >
      <span className={estilos.icone}>
        <Icone size={16} aria-hidden="true" />
      </span>
      <div className={estilos.texto}>{children}</div>
    </div>
  );
}
