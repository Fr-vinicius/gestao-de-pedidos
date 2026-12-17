import { useMutation } from '@tanstack/react-query';

import { analisesApi } from '../api/analisesApi';
import { moduloDesativado } from '../model/pergunta';

/**
 * Envia uma pergunta por vez. A resposta e o erro ficam até a próxima pergunta; o 503 de módulo
 * desativado vira o estado desligado da tela, e não um erro de envio.
 */
export function usePergunta() {
  const mutacao = useMutation({
    mutationFn: (pergunta: string) => analisesApi.perguntar(pergunta),
  });
  const erro = mutacao.error;
  const desativado = moduloDesativado(erro) ? erro.titulo : null;

  return {
    enviando: mutacao.isPending,
    resposta: mutacao.data ?? null,
    erro: desativado === null ? erro : null,
    desativado,
    enviar(pergunta: string) {
      if (!mutacao.isPending) {
        mutacao.mutate(pergunta);
      }
    },
  };
}
