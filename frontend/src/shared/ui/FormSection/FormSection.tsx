import { useId, type ReactNode } from 'react';

import estilos from './FormSection.module.css';

interface FormSectionProps {
  titulo: string;
  /** O ponto verde ao lado do título acende quando a seção está completa. */
  completa: boolean;
  children: ReactNode;
}

/** Uma linha do formulário em seções: o título com o ponto à esquerda, os campos à direita. */
export function FormSection({ titulo, completa, children }: FormSectionProps) {
  const id = useId();

  return (
    <section className={estilos.secao} aria-labelledby={id}>
      <h2 id={id} className={estilos.titulo}>
        {titulo}
        <span className={estilos.ponto} data-completa={completa || undefined} aria-hidden="true" />
        {completa && (
          <>
            {' '}
            <span className="visualmente-oculto">(completa)</span>
          </>
        )}
      </h2>
      <div className={estilos.campos}>{children}</div>
    </section>
  );
}
