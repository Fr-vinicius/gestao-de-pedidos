import { useState } from 'react';

import type { EscolhaDeCadastro } from '@/shared/model/escolhaDeCadastro';

import { useDebounce } from './useDebounce';

interface OpcoesDoCampoDeEscolha {
  valor: EscolhaDeCadastro | null;
  aoMudar: (valor: EscolhaDeCadastro | null) => void;
}

/**
 * O estado de um seletor de cadastro com busca: o texto digitado, a lista aberta e o termo da busca
 * (o texto depois da espera da busca). O texto digitado é o valor do campo, e a lista só sugere:
 * escolher um item troca o valor pelo cadastro, e digitar depois desfaz a escolha e volta a ser texto.
 */
export function useCampoDeEscolha({ valor, aoMudar }: OpcoesDoCampoDeEscolha) {
  const [texto, setTexto] = useState(valor?.nome ?? '');
  const [aberto, setAberto] = useState(false);
  const termo = useDebounce(texto.trim());

  return {
    texto,
    aberto,
    setAberto,
    termo,
    /** O termo já alcançou o texto: o resultado da busca vale para o que está no campo. */
    termoEmDia: termo === texto.trim(),
    digitar(novo: string) {
      setTexto(novo);
      aoMudar(novo.trim() === '' ? null : { tipo: 'texto', nome: novo });
    },
    /** Escreve no campo o nome do que foi escolhido; quem usa avisa a escolha do jeito dele. */
    mostrarEscolhido(nome: string) {
      setTexto(nome);
    },
  };
}
