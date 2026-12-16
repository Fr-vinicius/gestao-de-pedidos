import { useCallback, useSyncExternalStore } from 'react';

import { guardarTema, type Tema, temaAplicado } from '@/shared/lib/tema';

// O tema mora no atributo data-theme do <html>, e não num contexto: o script de public/tema.js o
// aplica antes do React existir, e todo componente que lê o tema enxerga o mesmo valor.
const ouvintes = new Set<() => void>();

function assinar(ouvinte: () => void): () => void {
  ouvintes.add(ouvinte);
  return () => ouvintes.delete(ouvinte);
}

function escolher(tema: Tema): void {
  guardarTema(tema);
  ouvintes.forEach((ouvinte) => ouvinte());
}

export function useTema(): { tema: Tema; escolher: (tema: Tema) => void; alternar: () => void } {
  const tema = useSyncExternalStore(assinar, temaAplicado);

  const alternar = useCallback(() => {
    escolher(temaAplicado() === 'dark' ? 'light' : 'dark');
  }, []);

  return { tema, escolher, alternar };
}
