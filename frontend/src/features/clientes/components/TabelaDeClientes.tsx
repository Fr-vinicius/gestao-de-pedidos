import { useAgora } from '@/shared/hooks/useAgora';
import { formatarData, formatarDataRelativa } from '@/shared/lib/formatadores';
import { AcoesDaLinha } from '@/shared/ui/AcoesDaLinha/AcoesDaLinha';
import { Skeleton } from '@/shared/ui/Skeleton/Skeleton';
import { Linha, Table, Td, Th } from '@/shared/ui/Table/Table';

import type { CampoDeOrdemDeClientes, Cliente, FiltroDeClientes } from '../model/cliente';
import estilos from './Cadastros.module.css';

/** O cliente que acabou de ser salvo: a linha dele entra destacada. A versão refaz o destaque. */
export interface Destaque {
  id: string;
  versao: number;
}

interface TabelaDeClientesProps {
  /** Nulo na primeira carga: a tabela mostra o esqueleto. */
  clientes: Cliente[] | null;
  atualizando: boolean;
  destaque: Destaque | null;
  ordem: FiltroDeClientes['ordem'];
  aoOrdenar: (campo: CampoDeOrdemDeClientes) => void;
  aoEditar: (cliente: Cliente) => void;
  aoExcluir: (cliente: Cliente) => void;
}

const LINHAS_DO_ESQUELETO = 5;

/**
 * Os clientes em tabela, em qualquer largura. No celular esconde a data de cadastro e rola de lado
 * dentro do próprio contêiner se precisar. Homônimos são linhas separadas: o e-mail e a data os
 * diferenciam.
 */
export function TabelaDeClientes({
  clientes,
  atualizando,
  destaque,
  ordem,
  aoOrdenar,
  aoEditar,
  aoExcluir,
}: TabelaDeClientesProps) {
  const agora = useAgora();
  const ordenacao = (campo: CampoDeOrdemDeClientes) => ({
    direcao: ordem.campo === campo ? ordem.direcao : null,
    aoOrdenar: () => aoOrdenar(campo),
  });

  return (
    <Table rotulo="Clientes" atualizando={atualizando}>
      <thead>
        <tr>
          <Th ordenacao={ordenacao('nome')}>Nome</Th>
          <Th ordenacao={ordenacao('email')}>E-mail</Th>
          <Th ocultarNoCelular ordenacao={ordenacao('data')}>
            Cadastrado em
          </Th>
          <Th alinhamento="direita">
            <span className="visualmente-oculto">Ações</span>
          </Th>
        </tr>
      </thead>
      <tbody>
        {clientes === null
          ? Array.from({ length: LINHAS_DO_ESQUELETO }, (_, indice) => (
              <Linha key={indice}>
                <Td>
                  <Skeleton largura="80%" />
                </Td>
                <Td>
                  <Skeleton largura="70%" />
                </Td>
                <Td ocultarNoCelular>
                  <Skeleton largura="60%" />
                </Td>
                <Td alinhamento="direita">
                  <Skeleton largura="50%" />
                </Td>
              </Linha>
            ))
          : clientes.map((cliente) => {
              const destacada = cliente.id === destaque?.id;
              return (
                <Linha
                  key={destacada ? `${cliente.id}:${destaque.versao}` : cliente.id}
                  destacada={destacada}
                >
                  <Td className={estilos.nome} title={cliente.nome}>
                    {cliente.nome}
                  </Td>
                  <Td className={estilos.email} title={cliente.email ?? undefined}>
                    {cliente.email ?? '—'}
                  </Td>
                  <Td className={estilos.secundario} ocultarNoCelular>
                    <time
                      dateTime={cliente.criadoEm.toISOString()}
                      title={formatarData(cliente.criadoEm)}
                    >
                      {formatarDataRelativa(cliente.criadoEm, agora)}
                    </time>
                  </Td>
                  <Td alinhamento="direita">
                    <AcoesDaLinha
                      nome={cliente.nome}
                      aoEditar={() => aoEditar(cliente)}
                      aoExcluir={() => aoExcluir(cliente)}
                    />
                  </Td>
                </Linha>
              );
            })}
      </tbody>
    </Table>
  );
}
