import { createContext } from 'react';

/** O elemento da topbar que recebe a ação principal da página. Nulo até a moldura montar. */
export const LugarDaAcao = createContext<HTMLElement | null>(null);
