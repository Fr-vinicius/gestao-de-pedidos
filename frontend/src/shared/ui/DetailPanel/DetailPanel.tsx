import { ChevronDown, ChevronUp, X } from 'lucide-react';
import { type KeyboardEvent, type ReactNode, useEffect, useId, useRef, useState } from 'react';
import { flushSync } from 'react-dom';

import { manterTabDentro } from '@/shared/lib/foco';

import { IconButton } from '../IconButton/IconButton';
import estilos from './DetailPanel.module.css';

export interface NavegacaoDoPainel {
  /** Nulo quando não há item anterior ou seguinte: o botão fica desativado. */
  anterior: (() => void) | null;
  proximo: (() => void) | null;
  rotuloAnterior: string;
  rotuloProximo: string;
}

interface DetailPanelProps {
  /** O topo do painel, que também é o nome do diálogo. */
  titulo: ReactNode;
  aoFechar: () => void;
  navegacao?: NavegacaoDoPainel;
  children: ReactNode;
}

/** A duração da animação em curso no elemento, em milissegundos; zero sem animação. */
function duracaoDaAnimacao(elemento: HTMLElement | null): number {
  const duracao = elemento ? getComputedStyle(elemento).animationDuration : '';
  const segundos = Number.parseFloat(duracao);
  return Number.isFinite(segundos) ? segundos * 1000 : 0;
}

/**
 * Painel lateral de detalhe por cima da página, como diálogo modal: foco preso dentro, Esc e o clique
 * fora fecham, e as setas para cima e para baixo trocam de item. No celular ocupa a tela inteira.
 * Entra deslizando da direita e sai pelo mesmo caminho, mais rápido. Quem abre devolve o foco a quem
 * abriu.
 */
export function DetailPanel({ titulo, aoFechar, navegacao, children }: DetailPanelProps) {
  const painel = useRef<HTMLDivElement>(null);
  const idDoTitulo = useId();
  const [saindo, setSaindo] = useState(false);
  const relogioDaSaida = useRef<ReturnType<typeof setTimeout> | undefined>(undefined);

  useEffect(() => {
    painel.current?.focus();
    return () => clearTimeout(relogioDaSaida.current);
  }, []);

  // Quem abre desmonta o painel ao fechar: a saída roda antes, e só depois o aviso sai. A marca de
  // saída entra na tela já aqui, para a duração lida ser a da animação de saída. Sem animação
  // (prefers-reduced-motion zera a duração), fecha na hora.
  function fechar() {
    if (saindo) {
      return;
    }
    flushSync(() => setSaindo(true));
    const espera = duracaoDaAnimacao(painel.current);
    if (espera === 0) {
      aoFechar();
    } else {
      relogioDaSaida.current = setTimeout(aoFechar, espera);
    }
  }

  function aoTeclar(evento: KeyboardEvent<HTMLDivElement>) {
    if (evento.key === 'Escape') {
      evento.stopPropagation();
      fechar();
      return;
    }
    const ir =
      evento.key === 'ArrowUp'
        ? navegacao?.anterior
        : evento.key === 'ArrowDown'
          ? navegacao?.proximo
          : undefined;
    if (ir) {
      evento.preventDefault();
      ir();
      return;
    }
    manterTabDentro(evento, painel.current);
  }

  return (
    <div
      className={estilos.fundo}
      data-saindo={saindo || undefined}
      onMouseDown={(evento) => {
        if (evento.target === evento.currentTarget) {
          fechar();
        }
      }}
    >
      <div
        ref={painel}
        className={estilos.painel}
        role="dialog"
        aria-modal="true"
        aria-labelledby={idDoTitulo}
        tabIndex={-1}
        onKeyDown={aoTeclar}
      >
        <div className={estilos.topo}>
          <div id={idDoTitulo} className={estilos.titulo}>
            {titulo}
          </div>
          <div className={estilos.acoes}>
            {navegacao && (
              <>
                <IconButton
                  rotulo={navegacao.rotuloAnterior}
                  icone={ChevronUp}
                  disabled={!navegacao.anterior}
                  onClick={() => navegacao.anterior?.()}
                />
                <IconButton
                  rotulo={navegacao.rotuloProximo}
                  icone={ChevronDown}
                  disabled={!navegacao.proximo}
                  onClick={() => navegacao.proximo?.()}
                />
              </>
            )}
            <IconButton rotulo="Fechar" icone={X} onClick={fechar} />
          </div>
        </div>
        <div className={estilos.corpo}>{children}</div>
      </div>
    </div>
  );
}
