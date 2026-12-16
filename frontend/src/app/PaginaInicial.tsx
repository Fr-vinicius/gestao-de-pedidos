import estilos from './PaginaInicial.module.css';

export function PaginaInicial() {
  return (
    <main className={estilos.pagina}>
      <h1 className={estilos.titulo}>Pedidos</h1>
      <p className={estilos.descricao}>Sistema de gestão de pedidos.</p>
    </main>
  );
}
