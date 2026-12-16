import type { Ref } from 'react';

import { useCampoDeEscolha } from '@/shared/hooks/useCampoDeEscolha';
import { formatarData } from '@/shared/lib/formatadores';
import type { EscolhaDeCadastro } from '@/shared/model/escolhaDeCadastro';
import { textoDoErro } from '@/shared/model/erroDaApi';
import { Combobox, type SituacaoDaBusca } from '@/shared/ui/Combobox/Combobox';

import { useBuscaDeClientes } from '../hooks/useBuscaDeClientes';
import type { Cliente } from '../model/cliente';

interface SelectDeClienteProps {
  valor: EscolhaDeCadastro | null;
  aoMudar: (valor: EscolhaDeCadastro | null) => void;
  erro?: string;
  aoSair?: () => void;
  /**
   * Os clientes de mesmo nome que a API devolveu num 422: o seletor abre com eles para a pessoa
   * escolher qual é. Mudam a cada resposta: quem usa remonta o seletor.
   */
  candidatos?: readonly Cliente[];
  ref?: Ref<HTMLInputElement>;
}

function detalheDoCliente(cliente: Cliente): string {
  return `${cliente.email ?? 'Sem e-mail'} · Cadastrado em ${formatarData(cliente.criadoEm)}`;
}

/**
 * Cliente do pedido: escolher um da lista envia o id; o texto digitado sem escolher vai como nome, e
 * a API usa o cliente com esse nome ou cadastra um novo.
 */
export function SelectDeCliente({
  valor,
  aoMudar,
  erro,
  aoSair,
  candidatos,
  ref,
}: SelectDeClienteProps) {
  const comCandidatos = (candidatos?.length ?? 0) > 0;
  const campo = useCampoDeEscolha({
    valor,
    aoMudar,
    textoInicial: candidatos?.[0]?.nome,
    abertoInicial: comCandidatos,
  });
  const usarCandidatos = comCandidatos && !campo.digitou;
  const busca = useBuscaDeClientes(
    campo.termo,
    !usarCandidatos && (campo.aberto || campo.texto !== ''),
  );
  const clientes = usarCandidatos ? (candidatos ?? []) : busca.clientes;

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
      rotulo="Cliente"
      obrigatorio
      placeholder="Buscar ou cadastrar cliente"
      erro={erro}
      texto={campo.texto}
      aoMudarTexto={campo.digitar}
      aberto={campo.aberto}
      aoMudarAberto={campo.setAberto}
      autoFocus={comCandidatos}
      opcoes={clientes.map((cliente) => ({
        id: cliente.id,
        rotulo: cliente.nome,
        detalhe: detalheDoCliente(cliente),
      }))}
      escolhida={valor?.tipo === 'existente' ? valor.id : null}
      aoEscolher={(opcao) => {
        campo.mostrarEscolhido(opcao.rotulo);
        aoMudar({ tipo: 'existente', id: opcao.id, nome: opcao.rotulo });
      }}
      semResultado={
        campo.termo === '' ? undefined : 'Cliente novo. Cadastro feito ao criar o pedido.'
      }
      situacao={situacao}
      aoSair={aoSair}
    />
  );
}
