import { CircleAlert, RotateCw } from 'lucide-react';

import { Button } from '../Button/Button';
import estilos from './ErrorState.module.css';

interface ErrorStateProps {
  /** O que houve, em uma frase. */
  mensagem: string;
  /** Sem esta ação (erro definitivo, como um 404), o botão não aparece. */
  aoTentarDeNovo?: () => void;
  tentando?: boolean;
}

/** Erro no lugar do bloco que falhou, e só nele: o resto da tela continua de pé. */
export function ErrorState({ mensagem, aoTentarDeNovo, tentando = false }: ErrorStateProps) {
  return (
    <div className={estilos.erro} role="alert">
      <p className={estilos.mensagem}>
        <CircleAlert className={estilos.icone} size={16} aria-hidden="true" />
        {mensagem}
      </p>
      {aoTentarDeNovo && (
        <Button variante="outline" icone={RotateCw} carregando={tentando} onClick={aoTentarDeNovo}>
          {tentando ? 'Tentando…' : 'Tentar novamente'}
        </Button>
      )}
    </div>
  );
}
