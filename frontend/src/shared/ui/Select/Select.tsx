import { ChevronDown } from 'lucide-react';
import { useId } from 'react';

import estilos from './Select.module.css';

export interface OpcaoDoSelect<T extends string> {
  valor: T;
  rotulo: string;
}

interface SelectProps<T extends string> {
  rotulo: string;
  /** O rótulo fica só para o leitor de tela, quando a opção já diz o que o campo é ("Todos os status"). */
  rotuloOculto?: boolean;
  opcoes: readonly OpcaoDoSelect<T>[];
  valor: T;
  aoMudar: (valor: T) => void;
}

/** Lista suspensa simples, com o select nativo: teclado, leitor de tela e celular de graça. */
export function Select<T extends string>({
  rotulo,
  rotuloOculto = false,
  opcoes,
  valor,
  aoMudar,
}: SelectProps<T>) {
  const id = useId();

  return (
    <div className={estilos.campo}>
      <label htmlFor={id} className={rotuloOculto ? 'visualmente-oculto' : estilos.rotulo}>
        {rotulo}
      </label>
      <div className={estilos.caixa}>
        <select
          id={id}
          className={estilos.select}
          value={valor}
          onChange={(evento) => {
            const escolhida = opcoes.find((opcao) => opcao.valor === evento.target.value);
            if (escolhida) {
              aoMudar(escolhida.valor);
            }
          }}
        >
          {opcoes.map((opcao) => (
            <option key={opcao.valor} value={opcao.valor}>
              {opcao.rotulo}
            </option>
          ))}
        </select>
        <ChevronDown className={estilos.seta} size={16} aria-hidden="true" />
      </div>
    </div>
  );
}
