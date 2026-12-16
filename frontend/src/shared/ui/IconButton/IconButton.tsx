import type { LucideIcon } from 'lucide-react';
import type { ButtonHTMLAttributes } from 'react';

import estilos from './IconButton.module.css';

interface IconButtonProps extends Omit<
  ButtonHTMLAttributes<HTMLButtonElement>,
  'children' | 'aria-label'
> {
  /** Nome acessível: o botão não tem texto visível. */
  rotulo: string;
  icone: LucideIcon;
  /** sm: 32px, para dentro de campo; md: 36px. No celular os dois têm 44px. */
  tamanho?: 'sm' | 'md';
}

export function IconButton({
  rotulo,
  icone: Icone,
  tamanho = 'md',
  type = 'button',
  className,
  ...props
}: IconButtonProps) {
  const classes = [estilos.botao, estilos[tamanho], className ?? ''].filter(Boolean).join(' ');

  return (
    <button {...props} type={type} className={classes} aria-label={rotulo} title={rotulo}>
      <Icone size={tamanho === 'sm' ? 16 : 20} aria-hidden="true" />
    </button>
  );
}
