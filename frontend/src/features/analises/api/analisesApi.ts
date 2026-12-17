import { z } from 'zod';

import { http } from '@/shared/api/http';
import type { components } from '@/shared/api/schema';

import type { RespostaDaPergunta } from '../model/pergunta';

type PerguntaRequest = components['schemas']['PerguntaRequest'];

// Argumentos e resultados são o JSON que a ferramenta recebeu e devolveu: objetos de forma livre.
const objetoLivre = z.record(z.string(), z.unknown());

const esquemaDaResposta = z.object({
  resposta: z.string(),
  consultas: z.array(
    z.object({ ferramenta: z.string(), argumentos: objetoLivre, resultado: objetoLivre }),
  ),
});

const esquemaDoStatus = z.object({ ativo: z.boolean() });

export function respostaDeDto(dto: z.infer<typeof esquemaDaResposta>): RespostaDaPergunta {
  return { texto: dto.resposta, consultas: dto.consultas };
}

export const analisesApi = {
  async perguntar(pergunta: string): Promise<RespostaDaPergunta> {
    const corpo: PerguntaRequest = { pergunta };
    return respostaDeDto(esquemaDaResposta.parse(await http.post('/analytics/ask', corpo)));
  },

  async ativo(): Promise<boolean> {
    return esquemaDoStatus.parse(await http.get('/analytics/ask/status')).ativo;
  },
};
