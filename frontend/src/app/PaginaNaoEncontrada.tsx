import { Link } from 'react-router';

import estilos from './PaginaNaoEncontrada.module.css';
import { CAMINHOS } from './navegacao';

export function PaginaNaoEncontrada() {
  return (
    <main className={estilos.pagina}>
      <div className={estilos.coluna}>
        <h1 className={estilos.titulo}>Página não encontrada</h1>
        <p className={estilos.descricao}>O endereço não corresponde a nenhuma tela do sistema.</p>
        <Link to={CAMINHOS.pedidos}>Ir para pedidos</Link>
      </div>
    </main>
  );
}
