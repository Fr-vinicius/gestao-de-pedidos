import { ShoppingBag } from 'lucide-react';
import type { ReactNode } from 'react';

import estilos from './Acesso.module.css';

interface LayoutDeAcessoProps {
  titulo: string;
  /** Link para a outra tela de acesso, embaixo do cartão. */
  alternativa: ReactNode;
  children: ReactNode;
}

/** Login e cadastro: a marca, o card no centro do painel e o link para a outra tela de acesso. */
export function LayoutDeAcesso({ titulo, alternativa, children }: LayoutDeAcessoProps) {
  return (
    <main className={estilos.pagina}>
      <div className={estilos.coluna}>
        <p className={estilos.marca}>
          <span className={estilos.logo} aria-hidden="true">
            <ShoppingBag size={16} />
          </span>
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
