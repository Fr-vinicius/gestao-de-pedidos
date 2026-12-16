import { ChevronLeft, ChevronRight } from 'lucide-react';

import { formatarNumero } from '@/shared/lib/formatadores';
import { ultimaPagina } from '@/shared/model/filtroDaLista';

import { IconButton } from '../IconButton/IconButton';
import estilos from './Pagination.module.css';

interface PaginationProps {
  pagina: number;
  tamanho: number;
  total: number;
  aoMudar: (pagina: number) => void;
}

/** Paginação pelos totais que a API devolve: o intervalo mostrado, a página e os dois botões. */
export function Pagination({ pagina, tamanho, total, aoMudar }: PaginationProps) {
  const paginas = ultimaPagina(total, tamanho);
  const inicio = total === 0 ? 0 : (pagina - 1) * tamanho + 1;
  const fim = Math.min(pagina * tamanho, total);

  return (
    <nav className={estilos.paginacao} aria-label="Paginação">
      <p className={estilos.intervalo}>
        {formatarNumero(inicio)}–{formatarNumero(fim)} de {formatarNumero(total)}
      </p>
      <div className={estilos.controles}>
        <IconButton
          rotulo="Ir para a página anterior"
          icone={ChevronLeft}
          disabled={pagina <= 1}
          onClick={() => aoMudar(pagina - 1)}
        />
        <p className={estilos.pagina} aria-current="page">
          Página {formatarNumero(pagina)} de {formatarNumero(paginas)}
        </p>
        <IconButton
          rotulo="Ir para a próxima página"
          icone={ChevronRight}
          disabled={pagina >= paginas}
          onClick={() => aoMudar(pagina + 1)}
        />
      </div>
    </nav>
  );
}
