import type { Ref } from 'react';

import { useCampoDeEscolha } from '@/shared/hooks/useCampoDeEscolha';
import { formatarMoeda } from '@/shared/lib/formatadores';
import type { EscolhaDeCadastro } from '@/shared/model/escolhaDeCadastro';
import { textoDoErro } from '@/shared/model/erroDaApi';
import { Combobox, type SituacaoDaBusca } from '@/shared/ui/Combobox/Combobox';

import { useBuscaDeProdutos } from '../hooks/useBuscaDeProdutos';
import type { Produto } from '../model/produto';

interface SelectDeProdutoProps {
  valor: EscolhaDeCadastro | null;
  /** O preço vem junto quando a escolha é um produto da lista; nulo com texto digitado ou vazio. */
  aoMudar: (valor: EscolhaDeCadastro | null, preco: number | null) => void;
  erro?: string;
  aoSair?: () => void;
  /** Os produtos de mesmo nome que a API devolveu num 422. Mudam a cada resposta: quem usa remonta. */
  candidatos?: readonly Produto[];
  ref?: Ref<HTMLInputElement>;
}

/**
 * Produto do pedido, com o preço ao lado do nome (é ele que diferencia produtos de mesmo nome).
 * Escolher um da lista envia o id; o texto digitado sem escolher vai como nome, e a API usa o produto
 * com esse nome ou cadastra um novo.
 */
export function SelectDeProduto({
  valor,
  aoMudar,
  erro,
  aoSair,
  candidatos,
  ref,
}: SelectDeProdutoProps) {
  const comCandidatos = (candidatos?.length ?? 0) > 0;
  const campo = useCampoDeEscolha({
    valor,
    aoMudar: (escolha) => aoMudar(escolha, null),
    textoInicial: candidatos?.[0]?.nome,
    abertoInicial: comCandidatos,
  });
  const usarCandidatos = comCandidatos && !campo.digitou;
  const busca = useBuscaDeProdutos(
    campo.termo,
    !usarCandidatos && (campo.aberto || campo.texto !== ''),
  );
  const produtos = usarCandidatos ? (candidatos ?? []) : busca.produtos;

  const situacao: SituacaoDaBusca = usarCandidatos
    ? { tipo: 'pronta' }
    : busca.erro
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
      autoFocus={comCandidatos}
      opcoes={produtos.map((produto) => ({
        id: produto.id,
        rotulo: produto.nome,
        lateral: formatarMoeda(produto.preco),
      }))}
      escolhida={valor?.tipo === 'existente' ? valor.id : null}
      aoEscolher={(opcao) => {
        const produto = produtos.find((candidato) => candidato.id === opcao.id);
        campo.mostrarEscolhido(opcao.rotulo);
        aoMudar({ tipo: 'existente', id: opcao.id, nome: opcao.rotulo }, produto?.preco ?? null);
      }}
      semResultado={
        campo.termo === '' ? undefined : 'Produto novo. Cadastro feito ao criar o pedido.'
      }
      situacao={situacao}
      aoSair={aoSair}
    />
  );
}
