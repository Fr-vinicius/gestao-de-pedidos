import { type KeyboardEvent, useEffect, useId, useRef } from 'react';

import { manterTabDentro } from '@/shared/lib/foco';

import { Button } from '../Button/Button';
import estilos from './ConfirmDialog.module.css';

interface ConfirmDialogProps {
  titulo: string;
  /** O que se perde ao confirmar. */
  descricao: string;
  rotuloConfirmar: string;
  rotuloCancelar: string;
  aoConfirmar: () => void;
  aoCancelar: () => void;
}

/**
 * Confirmação dentro da página, no lugar do confirm() do navegador. O foco começa no cancelar, a
 * opção que não perde nada; Esc e o clique fora cancelam.
 */
export function ConfirmDialog({
  titulo,
  descricao,
  rotuloConfirmar,
  rotuloCancelar,
  aoConfirmar,
  aoCancelar,
}: ConfirmDialogProps) {
  const dialogo = useRef<HTMLDivElement>(null);
  const cancelar = useRef<HTMLButtonElement>(null);
  const id = useId();

  useEffect(() => {
    cancelar.current?.focus();
  }, []);

  function aoTeclar(evento: KeyboardEvent<HTMLDivElement>) {
    if (evento.key === 'Escape') {
      evento.stopPropagation();
      aoCancelar();
      return;
    }
    manterTabDentro(evento, dialogo.current);
  }

  return (
    <div
      className={estilos.fundo}
      onMouseDown={(evento) => {
        if (evento.target === evento.currentTarget) {
          aoCancelar();
        }
      }}
    >
      <div
        ref={dialogo}
        className={estilos.dialogo}
        role="alertdialog"
        aria-modal="true"
        aria-labelledby={`${id}-titulo`}
        aria-describedby={`${id}-descricao`}
        onKeyDown={aoTeclar}
      >
        <h2 id={`${id}-titulo`} className={estilos.titulo}>
          {titulo}
        </h2>
        <p id={`${id}-descricao`} className={estilos.descricao}>
          {descricao}
        </p>
        <div className={estilos.acoes}>
          <Button ref={cancelar} variante="outline" onClick={aoCancelar}>
            {rotuloCancelar}
          </Button>
          <Button variante="danger" onClick={aoConfirmar}>
            {rotuloConfirmar}
          </Button>
        </div>
      </div>
    </div>
  );
}
