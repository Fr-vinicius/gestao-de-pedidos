import type { Ref } from 'react';

import { useCampoDeEscolha } from '@/shared/hooks/useCampoDeEscolha';
import { formatarMoeda } from '@/shared/lib/formatadores';
import type { EscolhaDeCadastro } from '@/shared/model/escolhaDeCadastro';
import { textoDoErro } from '@/shared/model/erroDaApi';
import { Combobox, type SituacaoDaBusca } from '@/shared/ui/Combobox/Combobox';

import { useBuscaDeProdutos } from '../hooks/useBuscaDeProdutos';

interface SelectDeProdutoProps {
  valor: EscolhaDeCadastro | null;
  /** O preço vem junto quando a escolha é um produto da lista; nulo com texto digitado ou vazio. */
  aoMudar: (valor: EscolhaDeCadastro | null, preco: number | null) => void;
  erro?: string;
  aoSair?: () => void;
  ref?: Ref<HTMLInputElement>;
}

/**
 * Produto do pedido, com o preço ao lado do nome (é ele que diferencia produtos de mesmo nome).
 * Escolher um da lista envia o id; o texto digitado sem escolher vai como nome, e a API cadastra um
 * produto novo, mesmo que já exista outro com esse nome.
 */
export function SelectDeProduto({ valor, aoMudar, erro, aoSair, ref }: SelectDeProdutoProps) {
  const campo = useCampoDeEscolha({ valor, aoMudar: (escolha) => aoMudar(escolha, null) });
  const busca = useBuscaDeProdutos(campo.termo, campo.aberto || campo.texto !== '');

  const situacao: SituacaoDaBusca = busca.erro
    ? { tipo: 'erro', mensagem: textoDoErro(busca.erro) }
    : busca.buscando || !campo.termoEmDia
      ? { tipo: 'buscando' }
      : { tipo: 'pronta' };

  return (
    <Combobox
      ref={ref}
      rotulo="Produto"
      obrigatorio
      placeholder="Buscar ou cadastrar produto"
      erro={erro}
      texto={campo.texto}
      aoMudarTexto={campo.digitar}
      aberto={campo.aberto}
      aoMudarAberto={campo.setAberto}
      opcoes={busca.produtos.map((produto) => ({
        id: produto.id,
        rotulo: produto.nome,
        lateral: formatarMoeda(produto.preco),
      }))}
      escolhida={valor?.tipo === 'existente' ? valor.id : null}
      aoEscolher={(opcao) => {
        const produto = busca.produtos.find((item) => item.id === opcao.id);
        campo.mostrarEscolhido(opcao.rotulo);
        aoMudar({ tipo: 'existente', id: opcao.id, nome: opcao.rotulo }, produto?.preco ?? null);
      }}
      situacao={situacao}
      aoSair={aoSair}
    />
  );
}
