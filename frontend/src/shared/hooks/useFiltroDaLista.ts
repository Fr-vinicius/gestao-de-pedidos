import { useMemo } from 'react';
import { useSearchParams } from 'react-router';

import {
  type FiltroOrdenado,
  filtroOrdenadoDaUrl,
  parametrosDaListaOrdenada,
} from '@/shared/model/filtroDaLista';
import { type OrdenacaoDaLista, proximaOrdemDaLista } from '@/shared/model/ordemDaLista';

import { useBuscaNaUrl } from './useBuscaNaUrl';

/**
 * Busca, ordem e página de uma lista, guardadas na URL. A busca digitada e a troca de ordem voltam à
 * primeira página. `ordenacao` é uma constante do módulo da lista: o filtro só é refeito quando a URL muda.
 */
export function useFiltroDaLista<C extends string>(ordenacao: OrdenacaoDaLista<C>) {
  const [parametros, setParametros] = useSearchParams();
  const filtro = useMemo(() => filtroOrdenadoDaUrl(parametros, ordenacao), [parametros, ordenacao]);

  function atualizar(mudanca: Partial<FiltroOrdenado<C>>, substituir: boolean) {
    setParametros(
      (atuais) =>
        parametrosDaListaOrdenada(
          { ...filtroOrdenadoDaUrl(atuais, ordenacao), ...mudanca },
          ordenacao,
        ),
      { replace: substituir, preventScrollReset: true },
    );
  }

  const busca = useBuscaNaUrl(filtro.busca, (texto) =>
    atualizar({ busca: texto, pagina: 1 }, true),
  );

  return {
    filtro,
    busca,
    ordenar: (campo: C) =>
      atualizar({ ordem: proximaOrdemDaLista(filtro.ordem, campo, ordenacao), pagina: 1 }, false),
    irParaPagina: (pagina: number, { substituir = false } = {}) =>
      atualizar({ pagina }, substituir),
    limpar: () => setParametros(new URLSearchParams()),
  };
}
