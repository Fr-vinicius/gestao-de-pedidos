import type { ReactNode } from 'react';

import { ErrorState } from '../ErrorState/ErrorState';
import { Pagination } from '../Pagination/Pagination';
import estilos from './ListaPaginada.module.css';

interface PaginaAtual {
  pagina: number;
  tamanho: number;
  total: number;
  aoMudar: (pagina: number) => void;
}

interface ListaPaginadaProps {
  /** Nome da região da lista para o leitor de tela. */
  rotulo: string;
  /** "4 clientes" com a lista na tela; "Carregando clientes…" na primeira carga. */
  contagem: string;
  /** Lista antiga na tela enquanto a nova chega: aparece "Atualizando…". */
  atualizando: boolean;
  /** Falha sem lista nenhuma para mostrar: o erro toma o lugar da lista, e só dela. */
  erro: { mensagem: string; aoTentarDeNovo: () => void; tentando: boolean } | null;
  /** O estado vazio (EmptyState), quando a lista chegou sem item. */
  vazio: ReactNode | null;
  /** Nula na primeira carga. */
  paginacao: PaginaAtual | null;
  /** A tabela, com o esqueleto na primeira carga. */
  children: ReactNode;
}

/**
 * O bloco de uma lista paginada com os estados do design system: primeira carga (a tabela traz o
 * esqueleto), atualizando, vazio e erro. A contagem e a página ficam em volta da tabela.
 */
export function ListaPaginada({
  rotulo,
  contagem,
  atualizando,
  erro,
  vazio,
  paginacao,
  children,
}: ListaPaginadaProps) {
  return (
    <section className={estilos.lista} aria-label={rotulo}>
      {erro ? (
        <div className={estilos.bloco}>
          <ErrorState
            mensagem={erro.mensagem}
            aoTentarDeNovo={erro.aoTentarDeNovo}
            tentando={erro.tentando}
          />
        </div>
      ) : vazio ? (
        <div className={estilos.bloco}>{vazio}</div>
      ) : (
        <>
          <p className={estilos.contagem} aria-live="polite">
            {contagem}
            {atualizando && <span className={estilos.atualizando}>Atualizando…</span>}
          </p>
          {children}
          {paginacao && <Pagination {...paginacao} />}
        </>
      )}
    </section>
  );
}
