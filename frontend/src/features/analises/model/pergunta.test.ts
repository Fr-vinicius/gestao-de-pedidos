import { describe, expect, it } from 'vitest';

import { ErroDaApi } from '@/shared/model/erroDaApi';

import {
  argumentosEmTexto,
  EXEMPLOS,
  moduloDesativado,
  nomeDaConsulta,
  perguntaSchema,
  trechosDaResposta,
} from './pergunta';

const numeros = (texto: string) =>
  trechosDaResposta(texto)
    .filter((trecho) => trecho.numero)
    .map((trecho) => trecho.texto);

describe('pergunta', () => {
  it('os exemplos são as quatro perguntas do enunciado', () => {
    expect(EXEMPLOS).toEqual([
      'Quantos pedidos temos hoje?',
      'Qual o tempo médio para aprovar os pedidos?',
      'Quantos pedidos estão pendentes?',
      'Qual o valor total de pedidos finalizados este mês?',
    ]);
  });

  it('a pergunta é obrigatória e tem até 300 caracteres, com os textos do backend', () => {
    expect(perguntaSchema.safeParse({ pergunta: '   ' }).error?.issues[0]?.message).toBe(
      'Campo obrigatório.',
    );
    expect(perguntaSchema.safeParse({ pergunta: 'a'.repeat(301) }).error?.issues[0]?.message).toBe(
      'Use no máximo 300 caracteres.',
    );
    expect(perguntaSchema.safeParse({ pergunta: 'a'.repeat(300) }).success).toBe(true);
  });

  it('separa os números da resposta como o backend os escreve em pt-BR', () => {
    expect(numeros('Hoje foram criados 12 pedidos, somando R$ 2.874,30.')).toEqual([
      '12',
      'R$ 2.874,30',
    ]);
    expect(numeros('O tempo médio de aprovação é 4 min 12 s, em 4.870 pedidos.')).toEqual([
      '4 min 12 s',
      '4.870',
    ]);
    expect(numeros('Alta de 12,4% desde 17/12/26 11:32.')).toEqual(['12,4%', '17/12/26 11:32']);
  });

  it('mantém o texto inteiro, na ordem, ao separar os números', () => {
    const texto = 'Há 3 pedidos pendentes, somando R$ 10,00.';

    expect(
      trechosDaResposta(texto)
        .map((trecho) => trecho.texto)
        .join(''),
    ).toBe(texto);
    expect(trechosDaResposta('Sem números.')).toEqual([{ texto: 'Sem números.', numero: false }]);
  });

  it('reconhece o 503 de módulo desativado pelo código, e não pelo status', () => {
    const desativado = new ErroDaApi({
      status: 503,
      titulo: 'Módulo de perguntas desativado. Configurar a chave do provedor no .env.',
      codigo: 'perguntas.desativado',
    });
    const provedorFora = new ErroDaApi({
      status: 503,
      titulo: 'Provedor de IA indisponível. Tentar novamente em instantes.',
      codigo: 'perguntas.provedor_indisponivel',
    });

    expect(moduloDesativado(desativado)).toBe(true);
    expect(moduloDesativado(provedorFora)).toBe(false);
    expect(moduloDesativado(new Error('x'))).toBe(false);
  });

  it('mostra a consulta pelo nome e os argumentos numa linha', () => {
    expect(nomeDaConsulta('contar_pedidos')).toBe('Contagem de pedidos');
    expect(nomeDaConsulta('ferramenta_nova')).toBe('ferramenta_nova');
    expect(argumentosEmTexto({ periodo: 'hoje', status: 'Pendente' })).toBe(
      'periodo: hoje · status: Pendente',
    );
  });
});
