import type { LucideIcon } from 'lucide-react';
import type { ButtonHTMLAttributes, ReactNode, Ref } from 'react';

import { Spinner } from '../Spinner/Spinner';
import estilos from './Button.module.css';

type Variante = 'primary' | 'outline' | 'ghost' | 'danger';

interface ButtonProps extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'children'> {
  children: ReactNode;
  variante?: Variante;
  icone?: LucideIcon;
  /** Desativa o botão e troca o ícone pelo spinner. O texto em gerúndio vem de quem usa. */
  carregando?: boolean;
  larguraTotal?: boolean;
  /** sm: 32px, para barra de filtros e linha de tabela; md: 36px, o padrão. No celular, 44px. */
  tamanho?: 'sm' | 'md';
  ref?: Ref<HTMLButtonElement>;
}

export function Button({
  children,
  variante = 'primary',
  icone: Icone,
  carregando = false,
  larguraTotal = false,
  tamanho = 'md',
  disabled,
  type = 'button',
  className,
  ...props
}: ButtonProps) {
  const classes = [
    estilos.botao,
    estilos[variante],
    estilos[tamanho],
    larguraTotal ? estilos.larguraTotal : '',
    className ?? '',
  ]
    .filter(Boolean)
    .join(' ');

  return (
    <button
      {...props}
      type={type}
      className={classes}
      disabled={disabled || carregando}
      aria-busy={carregando || undefined}
      data-carregando={carregando || undefined}
    >
      {carregando ? (
        <Spinner />
      ) : (
        Icone && <Icone className={estilos.icone} size={16} aria-hidden="true" />
      )}
      {children}
    </button>
  );
}
