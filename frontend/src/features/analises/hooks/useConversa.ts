import { useMutation } from '@tanstack/react-query';
import { useRef, useState } from 'react';

import { textoDoErro } from '@/shared/model/erroDaApi';

import { analisesApi } from '../api/analisesApi';
import {
  type MensagemDaConversa,
  moduloDesativado,
  TEXTO_DO_MODULO_DESATIVADO,
} from '../model/pergunta';
import { useModuloAtivo } from './useModuloAtivo';

/**
 * A conversa com o assistente: as falas da sessão ficam só em memória (somem ao recarregar ou sair) e
 * uma pergunta por vez vai para a API. O erro de uma pergunta vira uma fala da conversa. O módulo
 * desligado, dito pelo status ou pelo 503 de uma pergunta, trava o envio em vez de virar fala. Enquanto
 * o status não chega, a conversa segue como ligada.
 */
export function useConversa(aberta: boolean) {
  const modulo = useModuloAtivo(aberta);
  const [mensagens, setMensagens] = useState<readonly MensagemDaConversa[]>([]);
  const [desligadoNaPergunta, setDesligadoNaPergunta] = useState<string | null>(null);
  const proximoId = useRef(0);

  function acrescentar(mensagem: DistributiveOmit<MensagemDaConversa, 'id'>) {
    const id = proximoId.current++;
    setMensagens((atuais) => [...atuais, { ...mensagem, id }]);
  }

  // Os retornos ficam na mutação, e não na chamada: a resposta chega mesmo com o painel fechado.
  const mutacao = useMutation({
    mutationFn: (pergunta: string) => analisesApi.perguntar(pergunta),
    onSuccess: (resposta) => acrescentar({ tipo: 'resposta', resposta }),
    onError: (erro) => {
      if (moduloDesativado(erro)) {
        setDesligadoNaPergunta(erro.titulo);
      } else {
        acrescentar({ tipo: 'erro', texto: textoDoErro(erro) });
      }
    },
  });

  const desativado =
    desligadoNaPergunta ?? (modulo.data === false ? TEXTO_DO_MODULO_DESATIVADO : null);

  return {
    mensagens,
    pensando: mutacao.isPending,
    desativado,
    /** Envia a pergunta e diz se ela foi aceita: vazia, com outra em andamento ou desligado, não vai. */
    enviar(texto: string): boolean {
      const pergunta = texto.trim();
      if (pergunta === '' || mutacao.isPending || desativado !== null) {
        return false;
      }
      acrescentar({ tipo: 'pergunta', texto: pergunta });
      mutacao.mutate(pergunta);
      return true;
    },
  };
}

type DistributiveOmit<T, K extends PropertyKey> = T extends unknown ? Omit<T, K> : never;
