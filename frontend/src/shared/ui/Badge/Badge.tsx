import type { ReactNode } from 'react';

import estilos from './Badge.module.css';

export type TomDoBadge = 'success' | 'warning' | 'accent' | 'info' | 'danger' | 'neutral';

interface BadgeProps {
  tom: TomDoBadge;
  children: ReactNode;
  /** Ponto na cor do tom antes do texto. O texto continua lá: a cor sozinha não informa. */
  ponto?: boolean;
  /** O ponto pulsa, para estado em andamento. Parado com prefers-reduced-motion. */
  pulsando?: boolean;
}

/** Selo de texto curto com tom. Só conhece tons: quem sabe o que cada tom significa é quem usa. */
export function Badge({ tom, children, ponto = false, pulsando = false }: BadgeProps) {
  return (
    <span className={`${estilos.selo} ${estilos[tom]}`}>
      {ponto && (
        <span className={estilos.ponto} data-pulsando={pulsando || undefined} aria-hidden="true" />
      )}
      {children}
    </span>
  );
}
