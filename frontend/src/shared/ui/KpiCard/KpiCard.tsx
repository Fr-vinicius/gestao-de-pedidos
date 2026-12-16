import type { ReactNode } from 'react';

import { Skeleton } from '../Skeleton/Skeleton';
import estilos from './KpiCard.module.css';

interface KpiCardProps {
  rotulo: string;
  /** O número já formatado; nulo enquanto carrega. */
  valor: string | null;
  /** Ponto antes do rótulo, para ligar o card a um selo (o ponto é decorativo). */
  ponto?: ReactNode;
  /** Card que filtra: marcado quando o filtro dele está aplicado. */
  selecionado: boolean;
  aoEscolher: () => void;
}

/** Card de contagem que também é filtro: número, rótulo e nada decorativo. */
export function KpiCard({ rotulo, valor, ponto, selecionado, aoEscolher }: KpiCardProps) {
  return (
    <button type="button" className={estilos.card} aria-pressed={selecionado} onClick={aoEscolher}>
      <span className={estilos.rotulo}>
        {ponto}
        {rotulo}
      </span>{' '}
      <span className={estilos.valor}>{valor ?? <Skeleton forma="titulo" largura="40%" />}</span>
    </button>
  );
}
