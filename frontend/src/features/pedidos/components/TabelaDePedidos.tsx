import { ChevronRight } from 'lucide-react';
import type { MouseEvent, ReactNode } from 'react';
import { Link } from 'react-router';

import { useAgora } from '@/shared/hooks/useAgora';
import { formatarData, formatarDataRelativa, formatarMoeda } from '@/shared/lib/formatadores';
import { Skeleton } from '@/shared/ui/Skeleton/Skeleton';
import { Linha, Table, Td, Th } from '@/shared/ui/Table/Table';

import type { CampoDeOrdem, OrdemDosPedidos } from '../model/filtro';
import { numeroDoPedido, type Pedido } from '../model/pedido';
import { idDoLinkDoPedido } from './idDoLinkDoPedido';
import estilos from './PaginaDePedidos.module.css';
import { SeloDeStatus } from './SeloDeStatus';

interface TabelaDePedidosProps {
  /** Nulo na primeira carga: a tabela mostra o esqueleto. */
  pedidos: Pedido[] | null;
  atualizando: boolean;
  ordem: OrdemDosPedidos;
  aoOrdenar: (campo: CampoDeOrdem) => void;
  /** O pedido aberto no painel, com a linha marcada. */
  aberto: string | null;
  /** O pedido que acabou de ser criado: a linha dele entra destacada e o destaque se apaga. */
  criado: string | null;
  /** Os filtros da URL, que o link de cada pedido leva junto. */
  search: string;
  aoAbrir: (id: string) => void;
}

const LINHAS_DO_ESQUELETO = 5;

function Cabecalho({ ordem, aoOrdenar }: Pick<TabelaDePedidosProps, 'ordem' | 'aoOrdenar'>) {
  const ordenacao = (campo: CampoDeOrdem) => ({
    direcao: ordem.campo === campo ? ordem.direcao : null,
    aoOrdenar: () => aoOrdenar(campo),
  });
  return (
    <thead>
      <tr>
        <Th>Pedido</Th>
        <Th ordenacao={ordenacao('cliente')}>Cliente</Th>
        <Th ocultarNoCelular ordenacao={ordenacao('produto')}>
          Produto
        </Th>
        <Th ocultarNoCelular alinhamento="direita" ordenacao={ordenacao('valor')}>
          Valor
        </Th>
        <Th>Status</Th>
        <Th ocultarNoCelular ordenacao={ordenacao('data')}>
          Criado em
        </Th>
        <Th ocultarNoCelular>
          <span className="visualmente-oculto">Abrir</span>
        </Th>
      </tr>
    </thead>
  );
}

function Esqueleto() {
  const celula = (conteudo: ReactNode, ocultarNoCelular = false, direita = false) => (
    <Td ocultarNoCelular={ocultarNoCelular} alinhamento={direita ? 'direita' : 'esquerda'}>
      {conteudo}
    </Td>
  );
  return (
    <tbody>
      {Array.from({ length: LINHAS_DO_ESQUELETO }, (_, indice) => (
        <Linha key={indice}>
          {celula(<Skeleton largura="70%" />)}
          {celula(<Skeleton largura="80%" />)}
          {celula(<Skeleton largura="80%" />, true)}
          {celula(<Skeleton largura="60%" />, true, true)}
          {celula(<Skeleton largura="70%" />)}
          {celula(<Skeleton largura="60%" />, true)}
          {celula(null, true)}
        </Linha>
      ))}
    </tbody>
  );
}

/**
 * A lista em tabela, em qualquer largura. No celular mostra pedido, cliente e status: com o valor, o
 * selo do status não cabia em 390px e ficava cortado; o valor continua no detalhe. A linha inteira
 * abre o pedido, e a seta no fim dela mostra isso; pelo teclado, o link do número.
 */
export function TabelaDePedidos({
  pedidos,
  atualizando,
  ordem,
  aoOrdenar,
  aberto,
  criado,
  search,
  aoAbrir,
}: TabelaDePedidosProps) {
  const agora = useAgora();

  return (
    <Table rotulo="Pedidos" atualizando={atualizando}>
      <Cabecalho ordem={ordem} aoOrdenar={aoOrdenar} />
      {pedidos === null ? (
        <Esqueleto />
      ) : (
        <tbody>
          {pedidos.map((pedido) => (
            <Linha
              key={pedido.id}
              aoClicar={() => aoAbrir(pedido.id)}
              selecionada={pedido.id === aberto}
              destacada={pedido.id === criado}
            >
              <Td>
                <Link
                  id={idDoLinkDoPedido(pedido.id)}
                  className={estilos.numero}
                  to={{ pathname: pedido.id, search }}
                  state={{ daLista: true }}
                  // A linha também abre o pedido: sem isto, o clique no link abriria duas vezes.
                  onClick={(evento: MouseEvent) => evento.stopPropagation()}
                >
                  {numeroDoPedido(pedido.id)}
                </Link>
              </Td>
              <Td className={`${estilos.texto} ${estilos.cliente}`} title={pedido.cliente}>
                {pedido.cliente}
              </Td>
              <Td
                ocultarNoCelular
                className={`${estilos.texto} ${estilos.secundario}`}
                title={pedido.produto}
              >
                {pedido.produto}
              </Td>
              <Td ocultarNoCelular alinhamento="direita">
                {formatarMoeda(pedido.valor)}
              </Td>
              <Td>
                <SeloDeStatus status={pedido.status} />
              </Td>
              <Td ocultarNoCelular className={estilos.secundario}>
                <time
                  dateTime={pedido.dataCriacao.toISOString()}
                  title={formatarData(pedido.dataCriacao)}
                >
                  {formatarDataRelativa(pedido.dataCriacao, agora)}
                </time>
              </Td>
              <Td ocultarNoCelular className={estilos.abrir}>
                <ChevronRight className={estilos.seta} size={16} aria-hidden="true" />
              </Td>
            </Linha>
          ))}
        </tbody>
      )}
    </Table>
  );
}
