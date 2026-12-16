import estilos from './Skeleton.module.css';

type Forma = 'texto' | 'legenda' | 'titulo';

interface SkeletonProps {
  /** Altura de uma linha do estilo de texto que o esqueleto ocupa. */
  forma?: Forma;
  /** Largura relativa ao contêiner, para o esqueleto ter o formato do conteúdo. */
  largura?: `${number}%`;
}

/**
 * Bloco cinza no lugar do conteúdo que ainda está chegando. É decorativo: quem o usa anuncia o
 * carregamento ao leitor de tela. Só aparece depois de 300 ms.
 */
export function Skeleton({ forma = 'texto', largura = '100%' }: SkeletonProps) {
  return (
    <span
      className={`${estilos.esqueleto} ${estilos[forma]}`}
      style={{ width: largura }}
      aria-hidden="true"
    />
  );
}
