// O jsdom não tem matchMedia. Esta versão responde às consultas de largura (min-width e max-width
// em px, as que o app usa) a partir de uma largura simulada; qualquer outra consulta não vale.
const LARGURA_PADRAO = 1440;

let largura = LARGURA_PADRAO;
const ouvintes = new Set<() => void>();

function vale(consulta: string): boolean {
  const condicoes = [...consulta.matchAll(/\((min|max)-width:\s*(\d+)px\)/g)];
  return (
    condicoes.length > 0 &&
    condicoes.every(([, tipo, valor]) =>
      tipo === 'min' ? largura >= Number(valor) : largura <= Number(valor),
    )
  );
}

function listaDaConsulta(consulta: string): MediaQueryList {
  return {
    media: consulta,
    get matches() {
      return vale(consulta);
    },
    onchange: null,
    addEventListener: (_tipo: string, ouvinte: () => void) => ouvintes.add(ouvinte),
    removeEventListener: (_tipo: string, ouvinte: () => void) => ouvintes.delete(ouvinte),
    addListener: (ouvinte: () => void) => ouvintes.add(ouvinte),
    removeListener: (ouvinte: () => void) => ouvintes.delete(ouvinte),
    dispatchEvent: () => false,
  } as unknown as MediaQueryList;
}

/** Instala o matchMedia simulado, com a largura do desktop. Roda uma vez, no vitest.setup.ts. */
export function instalarTelaSimulada(): void {
  Object.defineProperty(window, 'matchMedia', {
    configurable: true,
    writable: true,
    value: listaDaConsulta,
  });
}

/** Volta à largura do desktop entre um teste e outro. */
export function redefinirTela(): void {
  largura = LARGURA_PADRAO;
  ouvintes.clear();
}

/** Muda a largura simulada e avisa quem acompanha as consultas. Chamar dentro de act(). */
export function simularLarguraDaTela(px: number): void {
  largura = px;
  ouvintes.forEach((ouvinte) => ouvinte());
}
