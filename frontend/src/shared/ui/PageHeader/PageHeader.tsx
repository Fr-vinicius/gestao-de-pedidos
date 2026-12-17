import type { ReactNode } from 'react';

import estilos from './PageHeader.module.css';

interface PageHeaderProps {
  titulo: string;
  /** A ação principal da página (um botão primário), na linha do título, à direita. */
  acao?: ReactNode;
}

/** O título da página: no design system do projeto, título não tem legenda embaixo. */
export function PageHeader({ titulo, acao }: PageHeaderProps) {
  return (
    <header className={estilos.cabecalho}>
      <h1 className={estilos.titulo}>{titulo}</h1>
      {acao}
    </header>
  );
}
