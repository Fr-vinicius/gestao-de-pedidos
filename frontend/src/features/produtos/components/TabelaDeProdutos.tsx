import { useAgora } from '@/shared/hooks/useAgora';
import { formatarData, formatarDataRelativa, formatarMoeda } from '@/shared/lib/formatadores';
import { AcoesDaLinha } from '@/shared/ui/AcoesDaLinha/AcoesDaLinha';
import { Skeleton } from '@/shared/ui/Skeleton/Skeleton';
import { Linha, Table, Td, Th } from '@/shared/ui/Table/Table';

import type { Produto } from '../model/produto';
import estilos from './Cadastros.module.css';

/** O produto que acabou de ser salvo: a linha dele entra destacada. A versão refaz o destaque. */
export interface Destaque {
  id: string;
  versao: number;
}

interface TabelaDeProdutosProps {
  /** Nulo na primeira carga: a tabela mostra o esqueleto. */
  produtos: Produto[] | null;
  atualizando: boolean;
  destaque: Destaque | null;
  aoEditar: (produto: Produto) => void;
  aoExcluir: (produto: Produto) => void;
}

const LINHAS_DO_ESQUELETO = 5;

/**
 * Os produtos em tabela, em qualquer largura, com o preço à direita. No celular esconde a data de
 * cadastro e rola de lado dentro do próprio contêiner se precisar. Homônimos são linhas separadas: o
 * preço e a data os diferenciam.
 */
export function TabelaDeProdutos({
  produtos,
  atualizando,
  destaque,
  aoEditar,
  aoExcluir,
}: TabelaDeProdutosProps) {
  const agora = useAgora();

  return (
    <Table rotulo="Produtos" atualizando={atualizando}>
      <thead>
        <tr>
          <Th>Nome</Th>
          <Th alinhamento="direita">Preço</Th>
          <Th ocultarNoCelular>Cadastrado em</Th>
          <Th alinhamento="direita">
            <span className="visualmente-oculto">Ações</span>
          </Th>
        </tr>
      </thead>
      <tbody>
        {produtos === null
          ? Array.from({ length: LINHAS_DO_ESQUELETO }, (_, indice) => (
              <Linha key={indice}>
                <Td>
                  <Skeleton largura="80%" />
                </Td>
                <Td alinhamento="direita">
                  <Skeleton largura="60%" />
                </Td>
                <Td ocultarNoCelular>
                  <Skeleton largura="60%" />
                </Td>
                <Td alinhamento="direita">
                  <Skeleton largura="50%" />
                </Td>
              </Linha>
            ))
          : produtos.map((produto) => {
              const destacada = produto.id === destaque?.id;
              return (
                <Linha
                  key={destacada ? `${produto.id}:${destaque.versao}` : produto.id}
                  destacada={destacada}
                >
                  <Td className={estilos.texto} title={produto.nome}>
                    {produto.nome}
                  </Td>
                  <Td alinhamento="direita">{formatarMoeda(produto.preco)}</Td>
                  <Td ocultarNoCelular>
                    <time
                      dateTime={produto.criadoEm.toISOString()}
                      title={formatarData(produto.criadoEm)}
                    >
                      {formatarDataRelativa(produto.criadoEm, agora)}
                    </time>
                  </Td>
                  <Td alinhamento="direita">
                    <AcoesDaLinha
                      nome={produto.nome}
                      aoEditar={() => aoEditar(produto)}
                      aoExcluir={() => aoExcluir(produto)}
                    />
                  </Td>
                </Linha>
              );
            })}
      </tbody>
    </Table>
  );
}
