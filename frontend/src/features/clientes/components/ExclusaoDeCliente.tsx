import { useState } from 'react';

import { ehNaoEncontrado, textoDoErro } from '@/shared/model/erroDaApi';
import { ConfirmDialog } from '@/shared/ui/ConfirmDialog/ConfirmDialog';
import { useToast } from '@/shared/ui/Toast/useToast';

import { useExcluirCliente } from '../hooks/useClientes';
import type { Cliente } from '../model/cliente';

interface ExclusaoDeClienteProps {
  cliente: Cliente;
  aoFechar: () => void;
}

/**
 * Confirmação da exclusão. Cliente com pedido não é excluído: o texto da API aparece no próprio
 * diálogo, que continua aberto. Cliente que já não existe fecha o diálogo e a lista se atualiza.
 */
export function ExclusaoDeCliente({ cliente, aoFechar }: ExclusaoDeClienteProps) {
  const exclusao = useExcluirCliente();
  const { mostrar } = useToast();
  const [erro, setErro] = useState<string | null>(null);

  function confirmar() {
    setErro(null);
    exclusao.excluir(cliente.id, {
      aoExcluir: () => {
        mostrar({ tom: 'neutro', titulo: 'Cliente excluído' });
        aoFechar();
      },
      aoFalhar: (falha) => {
        if (ehNaoEncontrado(falha)) {
          mostrar({
            tom: 'erro',
            titulo: textoDoErro(falha),
            descricao: 'A lista foi atualizada.',
          });
          aoFechar();
        } else {
          setErro(textoDoErro(falha));
        }
      },
    });
  }

  return (
    <ConfirmDialog
      titulo={`Excluir cliente ${cliente.nome}?`}
      descricao="A exclusão não pode ser desfeita."
      rotuloCancelar="Cancelar"
      rotuloConfirmar={exclusao.excluindo ? 'Excluindo…' : 'Excluir cliente'}
      confirmando={exclusao.excluindo}
      erro={erro}
      aoCancelar={aoFechar}
      aoConfirmar={confirmar}
    />
  );
}
