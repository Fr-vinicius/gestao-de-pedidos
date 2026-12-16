import type { LucideIcon } from 'lucide-react';
import { useId } from 'react';

import estilos from './Segmented.module.css';

export interface OpcaoDoSegmented<T extends string> {
  valor: T;
  rotulo: string;
  icone?: LucideIcon;
}

interface SegmentedProps<T extends string> {
  /** Nome acessível do grupo. */
  rotulo: string;
  opcoes: readonly OpcaoDoSegmented<T>[];
  valor: T;
  aoMudar: (valor: T) => void;
}

/**
 * Chave segmentada para escolher uma opção entre poucas. Por baixo é um grupo de rádios nativos: as
 * setas trocam a opção e o Tab entra e sai do grupo pela opção marcada, sem código de teclado.
 */
export function Segmented<T extends string>({ rotulo, opcoes, valor, aoMudar }: SegmentedProps<T>) {
  const nome = useId();

  return (
    <div role="radiogroup" aria-label={rotulo} className={estilos.grupo}>
      {opcoes.map(({ valor: valorDaOpcao, rotulo: rotuloDaOpcao, icone: Icone }) => (
        <label key={valorDaOpcao} className={estilos.opcao}>
          <input
            type="radio"
            className={estilos.radio}
            name={nome}
            value={valorDaOpcao}
            checked={valorDaOpcao === valor}
            onChange={() => aoMudar(valorDaOpcao)}
          />
          {Icone && <Icone className={estilos.icone} size={16} aria-hidden="true" />}
          <span className={estilos.rotulo}>{rotuloDaOpcao}</span>
        </label>
      ))}
    </div>
  );
}
