import { useEffect, useRef, useState } from 'react';

import { ESPERA_DA_BUSCA_MS } from './useDebounce';

/**
 * O texto do campo de busca de uma lista cujo filtro mora na URL. O texto digitado só é enviado
 * (`enviar`, que escreve na URL) depois da espera da busca; se a busca da URL mudar por fora (voltar,
 * limpar filtros), o campo acompanha.
 */
export function useBuscaNaUrl(buscaDaUrl: string, enviar: (busca: string) => void) {
  const [texto, setTexto] = useState(buscaDaUrl);
  const [enviada, setEnviada] = useState(buscaDaUrl);
  const relogio = useRef<ReturnType<typeof setTimeout> | undefined>(undefined);
  if (buscaDaUrl !== enviada) {
    setEnviada(buscaDaUrl);
    setTexto(buscaDaUrl);
  }

  useEffect(() => () => clearTimeout(relogio.current), []);

  function buscar(novo: string) {
    setTexto(novo);
    clearTimeout(relogio.current);
    relogio.current = setTimeout(() => {
      setEnviada(novo.trim());
      enviar(novo.trim());
    }, ESPERA_DA_BUSCA_MS);
  }

  return { texto, buscar };
}
