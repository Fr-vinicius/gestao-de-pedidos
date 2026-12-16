import { X } from 'lucide-react';
import { type KeyboardEvent, type ReactNode, useEffect, useId, useRef } from 'react';

import { useDevolverFoco } from '@/shared/hooks/useDevolverFoco';
import { focaveis, manterTabDentro } from '@/shared/lib/foco';

import { IconButton } from '../IconButton/IconButton';
import estilos from './Modal.module.css';

interface ModalProps {
  titulo: string;
  /** Pedido para fechar: Esc, o "Fechar" e o clique fora. Quem usa decide se fecha (ou pergunta antes). */
  aoFechar: () => void;
  /** Durante um envio o modal não fecha: Esc, o clique fora e o "Fechar" não respondem. */
  bloqueado?: boolean;
  children: ReactNode;
}

/**
 * Diálogo modal centrado na tela, para formulário curto. Foco preso dentro, começando no primeiro
 * campo; ao fechar, o foco volta a quem abriu. No celular ocupa a tela inteira.
 */
export function Modal({ titulo, aoFechar, bloqueado = false, children }: ModalProps) {
  const dialogo = useRef<HTMLDivElement>(null);
  const corpo = useRef<HTMLDivElement>(null);
  const idDoTitulo = useId();
  useDevolverFoco();

  useEffect(() => {
    (focaveis(corpo.current)[0] ?? dialogo.current)?.focus();
  }, []);

  function pedirParaFechar() {
    if (!bloqueado) {
      aoFechar();
    }
  }

  function aoTeclar(evento: KeyboardEvent<HTMLDivElement>) {
    if (evento.key === 'Escape') {
      evento.stopPropagation();
      pedirParaFechar();
      return;
    }
    manterTabDentro(evento, dialogo.current);
  }

  return (
    <div
      className={estilos.fundo}
      onMouseDown={(evento) => {
        if (evento.target === evento.currentTarget) {
          pedirParaFechar();
        }
      }}
    >
      <div
        ref={dialogo}
        className={estilos.dialogo}
        role="dialog"
        aria-modal="true"
        aria-labelledby={idDoTitulo}
        tabIndex={-1}
        onKeyDown={aoTeclar}
      >
        <div className={estilos.topo}>
          <h2 id={idDoTitulo} className={estilos.titulo}>
            {titulo}
          </h2>
          <IconButton rotulo="Fechar" icone={X} disabled={bloqueado} onClick={pedirParaFechar} />
        </div>
        <div ref={corpo} className={estilos.corpo}>
          {children}
        </div>
      </div>
    </div>
  );
}
