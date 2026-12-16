import type { ReactNode } from 'react';

import estilos from './EmptyState.module.css';

interface EmptyStateProps {
  titulo: string;
  descricao?: string;
  /** A ação que preenche o vazio, quando há uma. */
  acao?: ReactNode;
}

/** Bloco vazio: o que falta e como preencher. */
export function EmptyState({ titulo, descricao, acao }: EmptyStateProps) {
  return (
    <div className={estilos.vazio}>
      <p className={estilos.titulo}>{titulo}</p>
      {descricao && <p className={estilos.descricao}>{descricao}</p>}
      {acao && <div className={estilos.acao}>{acao}</div>}
    </div>
  );
}
