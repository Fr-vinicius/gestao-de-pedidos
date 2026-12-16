import { useCallback, useSyncExternalStore } from 'react';

/** Se a media query vale agora, acompanhando o redimensionamento da janela. */
export function useMediaQuery(consulta: string): boolean {
  const assinar = useCallback(
    (avisar: () => void) => {
      const lista = matchMedia(consulta);
      lista.addEventListener('change', avisar);
      return () => lista.removeEventListener('change', avisar);
    },
    [consulta],
  );

  return useSyncExternalStore(assinar, () => matchMedia(consulta).matches);
}
