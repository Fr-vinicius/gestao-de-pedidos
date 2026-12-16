// Aplica o tema antes do primeiro desenho da página, para não piscar o tema errado. É um arquivo
// próprio, e não um script embutido no index.html, porque a Content-Security-Policy do Nginx só
// aceita script da própria origem. Repete a regra de src/shared/lib/tema.ts.
(() => {
  const guardado = localStorage.getItem('tema');
  const sistema = matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
  document.documentElement.dataset.theme =
    guardado === 'light' || guardado === 'dark' ? guardado : sistema;
})();
