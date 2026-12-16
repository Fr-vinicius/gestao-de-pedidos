import estilos from './PageHeader.module.css';

interface PageHeaderProps {
  titulo: string;
  descricao?: string;
}

export function PageHeader({ titulo, descricao }: PageHeaderProps) {
  return (
    <header className={estilos.cabecalho}>
      <h1 className={estilos.titulo}>{titulo}</h1>
      {descricao && <p className={estilos.descricao}>{descricao}</p>}
    </header>
  );
}
