import { useState } from 'react';

import type { EscolhaDeCadastro } from '@/shared/model/escolhaDeCadastro';

import { useDebounce } from './useDebounce';

interface OpcoesDoCampoDeEscolha {
  valor: EscolhaDeCadastro | null;
  aoMudar: (valor: EscolhaDeCadastro | null) => void;
  /** Nome para começar quando ainda não há escolha (os candidatos de um nome ambíguo). */
  textoInicial?: string;
  /** Começa com a lista aberta (quando a tela pede que se escolha de novo). */
  abertoInicial?: boolean;
}

/**
 * O estado de um seletor de cadastro com busca: o texto digitado, a lista aberta e o termo da busca
 * (o texto depois da espera da busca). O texto digitado é o valor do campo, e a lista só ajuda:
 * escolher um item troca o valor pelo cadastro, e digitar depois volta a ser texto.
 */
export function useCampoDeEscolha({
  valor,
  aoMudar,
  textoInicial = '',
  abertoInicial = false,
}: OpcoesDoCampoDeEscolha) {
  const [texto, setTexto] = useState(valor?.nome ?? textoInicial);
  const [aberto, setAberto] = useState(abertoInicial);
  const [digitou, setDigitou] = useState(false);
  const termo = useDebounce(texto.trim());

  return {
    texto,
    aberto,
    setAberto,
    termo,
    /** O termo já alcançou o texto: o resultado da busca vale para o que está no campo. */
    termoEmDia: termo === texto.trim(),
    /** Alguém digitou desde que o campo abriu: a lista inicial (os candidatos) deixa de valer. */
    digitou,
    digitar(novo: string) {
      setTexto(novo);
      setDigitou(true);
      aoMudar(novo.trim() === '' ? null : { tipo: 'texto', nome: novo });
    },
    /** Escreve no campo o nome do que foi escolhido; quem usa avisa a escolha do jeito dele. */
    mostrarEscolhido(nome: string) {
      setTexto(nome);
    },
  };
}
