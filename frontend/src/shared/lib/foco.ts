import type { KeyboardEvent } from 'react';

// O que o Tab alcança dentro de um diálogo. Do grupo de rádios, só a opção marcada entra na ordem.
const FOCAVEIS = [
  'a[href]',
  'button:not(:disabled)',
  'input:not(:disabled):not([type="radio"])',
  'input[type="radio"]:checked:not(:disabled)',
  'select:not(:disabled)',
  'textarea:not(:disabled)',
  '[tabindex]:not([tabindex="-1"])',
].join(', ');

// Filtra todos os descendentes, em vez de pedir os focáveis direto ao seletor: com uma lista de
// seletores, o jsdom devolve na ordem da lista e não na ordem do documento.
export function focaveis(raiz: HTMLElement | null): HTMLElement[] {
  if (!raiz) {
    return [];
  }
  return Array.from(raiz.querySelectorAll<HTMLElement>('*')).filter((elemento) =>
    elemento.matches(FOCAVEIS),
  );
}

/** Prende o Tab dentro de um diálogo modal: do último volta ao primeiro, e ao contrário. */
export function manterTabDentro(
  evento: KeyboardEvent<HTMLElement>,
  raiz: HTMLElement | null,
): void {
  if (evento.key !== 'Tab' || !raiz) {
    return;
  }
  const lista = focaveis(raiz);
  const primeiro = lista[0];
  const ultimo = lista.at(-1);
  const atual = document.activeElement;
  if (evento.shiftKey && (atual === primeiro || atual === raiz)) {
    evento.preventDefault();
    ultimo?.focus();
  } else if (!evento.shiftKey && atual === ultimo) {
    evento.preventDefault();
    primeiro?.focus();
  }
}
