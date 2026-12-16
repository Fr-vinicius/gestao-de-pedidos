import estilos from './Spinner.module.css';

interface SpinnerProps {
  /** Texto lido pelo leitor de tela. Sem ele, o spinner é decorativo (o texto ao lado já diz o que acontece). */
  rotulo?: string;
  /** Só aparece depois de 300 ms: espera curta não pisca carregamento na tela. */
  comAtraso?: boolean;
}

export function Spinner({ rotulo, comAtraso = false }: SpinnerProps) {
  const classe = [estilos.spinner, comAtraso ? estilos.comAtraso : ''].filter(Boolean).join(' ');

  if (!rotulo) {
    return <span className={classe} aria-hidden="true" />;
  }
  return (
    <span role="status" className={estilos.comRotulo}>
      <span className={classe} aria-hidden="true" />
      <span className="visualmente-oculto">{rotulo}</span>
    </span>
  );
}
