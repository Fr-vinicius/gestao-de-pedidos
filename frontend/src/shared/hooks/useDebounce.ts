import { useEffect, useState } from 'react';

/**
 * A espera das buscas digitadas (seletores e lista): meio segundo sem tecla antes de ir à API. Mais
 * curta, quem digita devagar dispara uma consulta por letra.
 */
export const ESPERA_DA_BUSCA_MS = 500;

/** O valor só muda depois de `esperaMs` sem mudar: a busca não vai à API a cada tecla. */
export function useDebounce<T>(valor: T, esperaMs = ESPERA_DA_BUSCA_MS): T {
  const [atrasado, setAtrasado] = useState(valor);

  useEffect(() => {
    const relogio = setTimeout(() => setAtrasado(valor), esperaMs);
    return () => clearTimeout(relogio);
  }, [valor, esperaMs]);

  return atrasado;
}
