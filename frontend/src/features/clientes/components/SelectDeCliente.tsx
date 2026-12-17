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
  ref?: Ref<HTMLInputElement>;
}

function detalheDoCliente(cliente: Cliente): string {
  return `${cliente.email ?? 'Sem e-mail'} · Cadastrado em ${formatarData(cliente.criadoEm)}`;
}

/**
 * Cliente do pedido: escolher um da lista envia o id; o texto digitado sem escolher vai como nome, e
 * a API cadastra um cliente novo, mesmo que já exista outro com esse nome.
 */
export function SelectDeCliente({ valor, aoMudar, erro, aoSair, ref }: SelectDeClienteProps) {
  const campo = useCampoDeEscolha({ valor, aoMudar });
  const busca = useBuscaDeClientes(campo.termo, campo.aberto || campo.texto !== '');

  const situacao: SituacaoDaBusca = busca.erro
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
      opcoes={busca.clientes.map((cliente) => ({
        id: cliente.id,
        rotulo: cliente.nome,
        detalhe: detalheDoCliente(cliente),
      }))}
      escolhida={valor?.tipo === 'existente' ? valor.id : null}
      aoEscolher={(opcao) => {
        campo.mostrarEscolhido(opcao.rotulo);
        aoMudar({ tipo: 'existente', id: opcao.id, nome: opcao.rotulo });
      }}
      situacao={situacao}
      aoSair={aoSair}
    />
  );
}
