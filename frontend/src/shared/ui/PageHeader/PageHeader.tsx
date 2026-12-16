import estilos from './PageHeader.module.css';

interface PageHeaderProps {
  titulo: string;
}

/** O título da página, sozinho: no design system do projeto, título não tem legenda embaixo. */
export function PageHeader({ titulo }: PageHeaderProps) {
  return (
    <header className={estilos.cabecalho}>
      <h1 className={estilos.titulo}>{titulo}</h1>
    </header>
  );
}
