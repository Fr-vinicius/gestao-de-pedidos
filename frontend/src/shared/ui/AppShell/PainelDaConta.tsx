import { X } from 'lucide-react';
import { type KeyboardEvent, type ReactNode, useEffect, useRef } from 'react';

import { IconButton } from '../IconButton/IconButton';
import estilos from './PainelDaConta.module.css';

// O que o Tab alcança dentro do painel. Do grupo de rádios, só a opção marcada entra na ordem.
const FOCAVEIS = [
  'a[href]',
  'button:not(:disabled)',
  'input:not(:disabled):not([type="radio"])',
  'input[type="radio"]:checked:not(:disabled)',
].join(', ');

// Filtra todos os descendentes, em vez de pedir os focáveis direto ao seletor: com uma lista de
// seletores, o jsdom devolve na ordem da lista e não na ordem do documento.
function focaveis(raiz: HTMLElement | null): HTMLElement[] {
  if (!raiz) {
    return [];
  }
  return Array.from(raiz.querySelectorAll<HTMLElement>('*')).filter((elemento) =>
    elemento.matches(FOCAVEIS),
  );
}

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
    if (evento.key !== 'Tab' || !painel.current) {
      return;
    }
    const lista = focaveis(painel.current);
    const primeiro = lista[0];
    const ultimo = lista.at(-1);
    const atual = document.activeElement;
    if (evento.shiftKey && (atual === primeiro || atual === painel.current)) {
      evento.preventDefault();
      ultimo?.focus();
    } else if (!evento.shiftKey && atual === ultimo) {
      evento.preventDefault();
      primeiro?.focus();
    }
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
