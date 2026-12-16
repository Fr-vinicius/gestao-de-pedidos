import { useEffect, useState } from 'react';

/**
 * Ao sair da tela, o diálogo devolve o foco a quem estava com ele quando o diálogo abriu (o botão que
 * abriu). O elemento é lido no primeiro render, antes de qualquer efeito mover o foco para dentro.
 */
export function useDevolverFoco(): void {
  const [anterior] = useState(() => document.activeElement);

  useEffect(
    () => () => {
      if (anterior instanceof HTMLElement && anterior.isConnected) {
        anterior.focus();
      }
    },
    [anterior],
  );
}
