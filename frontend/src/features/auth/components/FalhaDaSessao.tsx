import { RotateCw } from 'lucide-react';

import { textoDoErro } from '@/shared/model/erroDaApi';
import { Alert } from '@/shared/ui/Alert/Alert';
import { Button } from '@/shared/ui/Button/Button';

import { useSessao } from '../hooks/useSessao';
import estilos from './Acesso.module.css';

/** Não deu para saber se há sessão (sem conexão, erro do servidor): mostra o motivo e tenta de novo. */
export function FalhaDaSessao({ erro }: { erro: unknown }) {
  const { tentarRestaurar } = useSessao();

  return (
    <main className={estilos.pagina}>
      <div className={estilos.coluna}>
        <Alert tom="danger">{textoDoErro(erro)}</Alert>
        <Button variante="outline" icone={RotateCw} onClick={tentarRestaurar}>
          Tentar novamente
        </Button>
      </div>
    </main>
  );
}
