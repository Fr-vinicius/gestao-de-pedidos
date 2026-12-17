import { useMutation } from '@tanstack/react-query';

import { analisesApi } from '../api/analisesApi';
import { moduloDesativado, TEXTO_DO_MODULO_DESATIVADO } from '../model/pergunta';
import { useModuloAtivo } from './useModuloAtivo';

/**
 * Envia uma pergunta por vez. A resposta e o erro ficam até a próxima pergunta. O módulo desligado,
 * dito pelo status ao abrir a tela ou pelo 503 de uma pergunta, vira o estado desligado da tela, e
 * não um erro de envio. Enquanto o status não chega, a tela segue como ligada.
 */
export function usePergunta() {
  const modulo = useModuloAtivo();
  const mutacao = useMutation({
    mutationFn: (pergunta: string) => analisesApi.perguntar(pergunta),
  });
  const erro = mutacao.error;
  const desativado = moduloDesativado(erro)
    ? erro.titulo
    : modulo.data === false
      ? TEXTO_DO_MODULO_DESATIVADO
      : null;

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
