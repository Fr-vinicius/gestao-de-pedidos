import { useState } from 'react';

import { ehNaoEncontrado, textoDoErro } from '@/shared/model/erroDaApi';
import { ConfirmDialog } from '@/shared/ui/ConfirmDialog/ConfirmDialog';
import { useToast } from '@/shared/ui/Toast/useToast';

import { useExcluirProduto } from '../hooks/useProdutos';
import type { Produto } from '../model/produto';

interface ExclusaoDeProdutoProps {
  produto: Produto;
  aoFechar: () => void;
}

/**
 * Confirmação da exclusão. Produto com pedido não é excluído: o texto da API aparece no próprio
 * diálogo, que continua aberto. Produto que já não existe fecha o diálogo e a lista se atualiza.
 */
export function ExclusaoDeProduto({ produto, aoFechar }: ExclusaoDeProdutoProps) {
  const exclusao = useExcluirProduto();
  const { mostrar } = useToast();
  const [erro, setErro] = useState<string | null>(null);

  function confirmar() {
    setErro(null);
    exclusao.excluir(produto.id, {
      aoExcluir: () => {
        mostrar({ tom: 'neutro', titulo: 'Produto excluído' });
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
      titulo={`Excluir produto ${produto.nome}?`}
      descricao="A exclusão não pode ser desfeita."
      rotuloCancelar="Cancelar"
      rotuloConfirmar={exclusao.excluindo ? 'Excluindo…' : 'Excluir produto'}
      confirmando={exclusao.excluindo}
      erro={erro}
      aoCancelar={aoFechar}
      aoConfirmar={confirmar}
    />
  );
}
