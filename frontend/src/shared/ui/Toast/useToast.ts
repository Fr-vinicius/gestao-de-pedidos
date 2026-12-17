import { createContext, useContext } from 'react';

/** Tom do ponto do aviso de status; o texto do aviso diz o status, o ponto só acompanha. */
export type TomDoPonto = 'warning' | 'info' | 'accent' | 'success';

export interface Toast {
  /** neutro: o tema oposto ao da página (status e sucesso). erro: fundo de erro. */
  tom: 'neutro' | 'erro';
  titulo: string;
  descricao?: string;
  ponto?: TomDoPonto;
  /** O aviso inteiro vira botão: clicar faz a ação e some com o aviso. */
  aoClicar?: () => void;
}

export interface ValorDosToasts {
  mostrar: (toast: Toast) => void;
}

export const ContextoDosToasts = createContext<ValorDosToasts | null>(null);

/** Mostra avisos no canto da tela. Precisa do ProvedorDeToasts em volta do app. */
export function useToast(): ValorDosToasts {
  const valor = useContext(ContextoDosToasts);
  if (!valor) {
    throw new Error('useToast precisa estar dentro do ProvedorDeToasts.');
  }
  return valor;
}
