import { Search, X } from 'lucide-react';
import { useRef } from 'react';

import { IconButton } from '../IconButton/IconButton';
import estilos from './SearchInput.module.css';

interface SearchInputProps {
  /** Nome acessível do campo: o rótulo não aparece, o ícone e o placeholder dizem o que é. */
  rotulo: string;
  valor: string;
  aoMudar: (valor: string) => void;
  placeholder?: string;
}

export function SearchInput({ rotulo, valor, aoMudar, placeholder }: SearchInputProps) {
  const campo = useRef<HTMLInputElement>(null);

  return (
    <div className={estilos.busca}>
      <Search className={estilos.lupa} size={16} aria-hidden="true" />
      <input
        ref={campo}
        type="search"
        className={estilos.campo}
        aria-label={rotulo}
        placeholder={placeholder}
        value={valor}
        maxLength={120}
        onChange={(evento) => aoMudar(evento.target.value)}
      />
      {valor && (
        <IconButton
          className={estilos.limpar}
          tamanho="sm"
          rotulo="Limpar busca"
          icone={X}
          onClick={() => {
            aoMudar('');
            campo.current?.focus();
          }}
        />
      )}
    </div>
  );
}
