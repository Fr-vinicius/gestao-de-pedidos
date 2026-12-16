import { type KeyboardEvent, useEffect, useId, useRef } from 'react';

import { useDevolverFoco } from '@/shared/hooks/useDevolverFoco';
import { manterTabDentro } from '@/shared/lib/foco';

import { Alert } from '../Alert/Alert';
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
  /** A ação confirmada está em andamento: o confirmar mostra o spinner e nada cancela. */
  confirmando?: boolean;
  /** Por que a ação falhou: aparece dentro do diálogo, que continua aberto. */
  erro?: string | null;
}

/**
 * Confirmação dentro da página, no lugar do confirm() do navegador. O foco começa no cancelar, a
 * opção que não perde nada; Esc e o clique fora cancelam. Ao fechar, o foco volta a quem abriu.
 */
export function ConfirmDialog({
  titulo,
  descricao,
  rotuloConfirmar,
  rotuloCancelar,
  aoConfirmar,
  aoCancelar,
  confirmando = false,
  erro = null,
}: ConfirmDialogProps) {
  const dialogo = useRef<HTMLDivElement>(null);
  const cancelar = useRef<HTMLButtonElement>(null);
  const id = useId();
  useDevolverFoco();

  useEffect(() => {
    cancelar.current?.focus();
  }, []);

  function pedirParaCancelar() {
    if (!confirmando) {
      aoCancelar();
    }
  }

  function aoTeclar(evento: KeyboardEvent<HTMLDivElement>) {
    if (evento.key === 'Escape') {
      evento.stopPropagation();
      pedirParaCancelar();
      return;
    }
    manterTabDentro(evento, dialogo.current);
  }

  return (
    <div
      className={estilos.fundo}
      onMouseDown={(evento) => {
        if (evento.target === evento.currentTarget) {
          pedirParaCancelar();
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
        {erro && (
          <div className={estilos.erro}>
            <Alert tom="danger">{erro}</Alert>
          </div>
        )}
        <div className={estilos.acoes}>
          <Button ref={cancelar} variante="outline" disabled={confirmando} onClick={aoCancelar}>
            {rotuloCancelar}
          </Button>
          <Button variante="danger" carregando={confirmando} onClick={aoConfirmar}>
            {rotuloConfirmar}
          </Button>
        </div>
      </div>
    </div>
  );
}
