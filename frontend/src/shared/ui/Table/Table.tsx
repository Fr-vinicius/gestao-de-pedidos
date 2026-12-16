import { ArrowDown, ArrowUp, ChevronsUpDown } from 'lucide-react';
import type { HTMLAttributes, ReactNode, TdHTMLAttributes } from 'react';

import estilos from './Table.module.css';

function classes(...nomes: (string | false | undefined)[]): string {
  return nomes.filter(Boolean).join(' ');
}

interface TableProps {
  /** Nome da região que rola: o leitor de tela anuncia a tabela por ele. */
  rotulo: string;
  /** Conteúdo antigo enquanto o novo chega: fica a 55% e marcado como ocupado. */
  atualizando?: boolean;
  children: ReactNode;
}

/**
 * Tabela do design system. É tabela em qualquer largura: quando não cabe, rola de lado dentro do
 * próprio contêiner, e a página não. O cabeçalho fica fixo enquanto a lista rola.
 */
export function Table({ rotulo, atualizando = false, children }: TableProps) {
  return (
    // A região rola: precisa de foco para rolar pelo teclado.
    <div className={estilos.rolagem} role="region" aria-label={rotulo} tabIndex={0}>
      <table className={estilos.tabela} aria-busy={atualizando || undefined}>
        {children}
      </table>
    </div>
  );
}

type Alinhamento = 'esquerda' | 'direita';
export type DirecaoDaOrdem = 'asc' | 'desc';

interface ThProps {
  children: ReactNode;
  alinhamento?: Alinhamento;
  /** Coluna que se esconde abaixo de 768px, para a tabela caber no celular. */
  ocultarNoCelular?: boolean;
  /** Coluna ordenável: a direção atual (nula se a ordem é por outra coluna) e a troca. */
  ordenacao?: { direcao: DirecaoDaOrdem | null; aoOrdenar: () => void };
}

const ARIA_SORT = { asc: 'ascending', desc: 'descending' } as const;

export function Th({ children, alinhamento = 'esquerda', ocultarNoCelular, ordenacao }: ThProps) {
  const direcao = ordenacao?.direcao ?? null;
  const Icone = direcao === 'asc' ? ArrowUp : direcao === 'desc' ? ArrowDown : ChevronsUpDown;

  return (
    <th
      scope="col"
      className={classes(
        estilos.th,
        alinhamento === 'direita' && estilos.direita,
        ocultarNoCelular && estilos.ocultarNoCelular,
      )}
      aria-sort={ordenacao ? (direcao ? ARIA_SORT[direcao] : 'none') : undefined}
    >
      {ordenacao ? (
        <button type="button" className={estilos.ordenar} onClick={ordenacao.aoOrdenar}>
          {children}
          <Icone
            className={classes(estilos.seta, !direcao && estilos.setaInativa)}
            size={14}
            aria-hidden="true"
          />
        </button>
      ) : (
        children
      )}
    </th>
  );
}

interface TdProps extends TdHTMLAttributes<HTMLTableCellElement> {
  alinhamento?: Alinhamento;
  ocultarNoCelular?: boolean;
}

export function Td({ alinhamento = 'esquerda', ocultarNoCelular, className, ...props }: TdProps) {
  return (
    <td
      {...props}
      className={classes(
        estilos.td,
        alinhamento === 'direita' && estilos.direita,
        ocultarNoCelular && estilos.ocultarNoCelular,
        className,
      )}
    />
  );
}

interface LinhaProps extends HTMLAttributes<HTMLTableRowElement> {
  /** A linha inteira responde ao clique. Pelo teclado, quem usa põe um link ou botão numa célula. */
  aoClicar?: () => void;
  /** Linha do item aberto em outro lugar (um painel de detalhe). */
  selecionada?: boolean;
  /** Linha de um item que acabou de chegar: entra com um destaque que se apaga sozinho. */
  destacada?: boolean;
}

export function Linha({ aoClicar, selecionada, destacada, className, ...props }: LinhaProps) {
  return (
    <tr
      {...props}
      className={classes(estilos.linha, aoClicar && estilos.clicavel, className)}
      data-selecionada={selecionada || undefined}
      data-destacada={destacada || undefined}
      onClick={aoClicar}
    />
  );
}
