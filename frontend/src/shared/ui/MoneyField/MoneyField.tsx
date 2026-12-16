import { type Ref, useId } from 'react';

import { formatarDecimal } from '@/shared/lib/formatadores';
import { interpretarDinheiro, valorDosDigitos } from '@/shared/model/dinheiro';

import estilos from './MoneyField.module.css';

interface MoneyFieldProps {
  rotulo: string;
  valor: number | null;
  aoMudar: (valor: number | null) => void;
  obrigatorio?: boolean;
  ajuda?: string;
  erro?: string;
  aoSair?: () => void;
  ref?: Ref<HTMLInputElement>;
}

/**
 * Campo de R$ com máscara: os dígitos entram como centavos ("24990" mostra "249,90") e o texto
 * colado é lido como valor ("1.234,56" ou "1234.56"). O valor que sai é número, ou nulo se vazio.
 */
export function MoneyField({
  rotulo,
  valor,
  aoMudar,
  obrigatorio = false,
  ajuda,
  erro,
  aoSair,
  ref,
}: MoneyFieldProps) {
  const id = useId();
  const idDaAjuda = `${id}-ajuda`;
  const idDoErro = `${id}-erro`;
  const descricoes = [ajuda ? idDaAjuda : '', erro ? idDoErro : ''].filter(Boolean).join(' ');

  return (
    <div className={estilos.campo}>
      <div className={estilos.rotulo}>
        <label htmlFor={id}>{rotulo}</label>
        {obrigatorio && (
          <span className={estilos.obrigatorio} aria-hidden="true">
            {' *'}
          </span>
        )}
      </div>
      <div className={estilos.caixa}>
        <span className={estilos.moeda} aria-hidden="true">
          R$
        </span>
        <input
          ref={ref}
          id={id}
          type="text"
          inputMode="numeric"
          autoComplete="off"
          className={estilos.entrada}
          placeholder="0,00"
          value={valor === null ? '' : formatarDecimal(valor)}
          aria-required={obrigatorio || undefined}
          aria-invalid={erro ? true : undefined}
          aria-describedby={descricoes || undefined}
          onChange={(evento) => {
            const novo = valorDosDigitos(evento.target.value);
            if (novo !== undefined) {
              aoMudar(novo);
            }
          }}
          onPaste={(evento) => {
            evento.preventDefault();
            const colado = interpretarDinheiro(evento.clipboardData.getData('text'));
            if (colado !== null) {
              aoMudar(colado);
            }
          }}
          onBlur={aoSair}
        />
      </div>
      {ajuda && (
        <p id={idDaAjuda} className={estilos.ajuda}>
          {ajuda}
        </p>
      )}
      {erro && (
        <p id={idDoErro} className={estilos.erro}>
          {erro}
        </p>
      )}
    </div>
  );
}
