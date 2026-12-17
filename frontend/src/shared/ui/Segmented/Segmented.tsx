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
  /**
   * bandeja: opções coladas numa faixa rebaixada (a chave de tema). chips: opções separadas, com
   * borda, como a barra de filtros de uma lista.
   */
  variante?: 'bandeja' | 'chips';
  className?: string;
}

/**
 * Chave segmentada para escolher uma opção entre poucas. Por baixo é um grupo de rádios nativos: as
 * setas trocam a opção e o Tab entra e sai do grupo pela opção marcada, sem código de teclado.
 */
export function Segmented<T extends string>({
  rotulo,
  opcoes,
  valor,
  aoMudar,
  variante = 'bandeja',
  className,
}: SegmentedProps<T>) {
  const nome = useId();
  const classes = [estilos.grupo, estilos[variante], className ?? ''].filter(Boolean).join(' ');

  return (
    <div role="radiogroup" aria-label={rotulo} className={classes}>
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
          {Icone && <Icone className={estilos.icone} size={14} aria-hidden="true" />}
          <span className={estilos.rotulo}>{rotuloDaOpcao}</span>
        </label>
      ))}
    </div>
  );
}
