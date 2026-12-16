import { Package } from 'lucide-react';
import type { ReactNode } from 'react';

import estilos from './Acesso.module.css';

interface LayoutDeAcessoProps {
  titulo: string;
  /** Link para a outra tela de acesso, embaixo do cartão. */
  alternativa: ReactNode;
  children: ReactNode;
}

export function LayoutDeAcesso({ titulo, alternativa, children }: LayoutDeAcessoProps) {
  return (
    <main className={estilos.pagina}>
      <div className={estilos.coluna}>
        <p className={estilos.marca}>
          <Package className={estilos.marcaIcone} size={20} aria-hidden="true" />
          Gestão de Pedidos
        </p>
        <section className={estilos.cartao} aria-labelledby="titulo-do-acesso">
          <h1 id="titulo-do-acesso" className={estilos.titulo}>
            {titulo}
          </h1>
          {children}
        </section>
        <p className={estilos.alternativa}>{alternativa}</p>
      </div>
    </main>
  );
}
