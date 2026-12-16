import { useMemo } from 'react';
import { useSearchParams } from 'react-router';

import {
  type FiltroDaLista,
  filtroDaListaDaUrl,
  parametrosDaLista,
} from '@/shared/model/filtroDaLista';

import { useBuscaNaUrl } from './useBuscaNaUrl';

/** Busca e página de uma lista, guardadas na URL. A busca digitada volta à primeira página. */
export function useFiltroDaLista() {
  const [parametros, setParametros] = useSearchParams();
  const filtro = useMemo(() => filtroDaListaDaUrl(parametros), [parametros]);

  function atualizar(mudanca: Partial<FiltroDaLista>, substituir: boolean) {
    setParametros((atuais) => parametrosDaLista({ ...filtroDaListaDaUrl(atuais), ...mudanca }), {
      replace: substituir,
      preventScrollReset: true,
    });
  }

  const busca = useBuscaNaUrl(filtro.busca, (texto) =>
    atualizar({ busca: texto, pagina: 1 }, true),
  );

  return {
    filtro,
    busca,
    irParaPagina: (pagina: number, { substituir = false } = {}) =>
      atualizar({ pagina }, substituir),
    limpar: () => setParametros(new URLSearchParams()),
  };
}
