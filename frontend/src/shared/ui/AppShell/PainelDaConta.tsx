import { X } from 'lucide-react';
import { type KeyboardEvent, type ReactNode, useEffect, useRef } from 'react';

import { focaveis, manterTabDentro } from '@/shared/lib/foco';

import { IconButton } from '../IconButton/IconButton';
import estilos from './PainelDaConta.module.css';

interface PainelDaContaProps {
  id: string;
  titulo: string;
  aoFechar: () => void;
  children: ReactNode;
}

/**
 * Painel da conta no celular, por cima da tela: diálogo modal com o foco preso dentro. Esc, o botão
 * de fechar e o clique fora fecham; quem abriu devolve o foco ao botão que o abriu.
 */
export function PainelDaConta({ id, titulo, aoFechar, children }: PainelDaContaProps) {
  const painel = useRef<HTMLDivElement>(null);

  useEffect(() => {
    focaveis(painel.current)[0]?.focus();
  }, []);

  function aoTeclar(evento: KeyboardEvent<HTMLDivElement>) {
    if (evento.key === 'Escape') {
      evento.stopPropagation();
      aoFechar();
      return;
    }
    manterTabDentro(evento, painel.current);
  }

  return (
    <div
      className={estilos.fundo}
      onMouseDown={(evento) => {
        if (evento.target === evento.currentTarget) {
          aoFechar();
        }
      }}
    >
      <div
        ref={painel}
        id={id}
        className={estilos.painel}
        role="dialog"
        aria-modal="true"
        aria-labelledby={`${id}-titulo`}
        tabIndex={-1}
        data-theme="dark"
        onKeyDown={aoTeclar}
      >
        <div className={estilos.cabecalho}>
          <h2 id={`${id}-titulo`} className={estilos.titulo}>
            {titulo}
          </h2>
          <IconButton rotulo="Fechar" icone={X} onClick={aoFechar} />
        </div>
        {children}
      </div>
    </div>
  );
}
