import { Check, Clock, type LucideIcon, RefreshCw } from 'lucide-react';
import { useOutletContext, useParams } from 'react-router';

import { formatarData, formatarDataComSegundos, formatarMoeda } from '@/shared/lib/formatadores';
import { ErroDaApi, textoDoErro } from '@/shared/model/erroDaApi';
import { DetailPanel } from '@/shared/ui/DetailPanel/DetailPanel';
import { ErrorState } from '@/shared/ui/ErrorState/ErrorState';
import { Skeleton } from '@/shared/ui/Skeleton/Skeleton';

import { usePedido } from '../hooks/usePedidos';
import {
  numeroDoPedido,
  type PedidoDetalhado,
  type StatusDoPedido,
  TOM_DO_STATUS,
} from '../model/pedido';
import type { ContextoDaLista } from './PaginaDePedidos';
import estilos from './PainelDoPedido.module.css';
import { SeloDeStatus } from './SeloDeStatus';

/** O ícone de cada passo do histórico: esperando, em processamento e concluído. */
const ICONE_DO_STATUS: Record<StatusDoPedido, LucideIcon> = {
  Pendente: Clock,
  Processando: RefreshCw,
  Finalizado: Check,
};

function Dados({ pedido }: { pedido: PedidoDetalhado }) {
  return (
    <>
      <dl className={estilos.dados}>
        <div>
          <dt>Cliente</dt>
          <dd>{pedido.cliente}</dd>
        </div>
        <div>
          <dt>Produto</dt>
          <dd>{pedido.produto}</dd>
        </div>
        <div>
          <dt>Valor</dt>
          <dd className={estilos.valor}>{formatarMoeda(pedido.valor)}</dd>
        </div>
        <div>
          <dt>Criado em</dt>
          <dd>
            <time dateTime={pedido.dataCriacao.toISOString()}>
              {formatarData(pedido.dataCriacao)}
            </time>
          </dd>
        </div>
      </dl>

      <section className={estilos.historico} aria-labelledby="historico-do-pedido">
        <h3 id="historico-do-pedido" className={estilos.subtitulo}>
          Histórico de status
        </h3>
        <ol className={estilos.linhaDoTempo}>
          {pedido.historico.map((alteracao) => {
            const Icone = ICONE_DO_STATUS[alteracao.statusNovo];
            return (
              <li key={alteracao.statusNovo} className={estilos.passo}>
                <span
                  className={`${estilos.marca} ${estilos[TOM_DO_STATUS[alteracao.statusNovo]]}`}
                  aria-hidden="true"
                >
                  <Icone size={16} />
                </span>
                <span>{alteracao.statusNovo}</span>
                <time className={estilos.quando} dateTime={alteracao.ocorridoEm.toISOString()}>
                  {formatarDataComSegundos(alteracao.ocorridoEm)}
                </time>
              </li>
            );
          })}
        </ol>
      </section>
    </>
  );
}

function Carregando() {
  return (
    <div className={estilos.carregando}>
      <span className="visualmente-oculto" role="status">
        Carregando pedido…
      </span>
      {Array.from({ length: 4 }, (_, indice) => (
        <div key={indice} className={estilos.esqueleto}>
          <Skeleton forma="legenda" largura="30%" />
          <Skeleton largura="70%" />
        </div>
      ))}
    </div>
  );
}

/**
 * Detalhe do pedido num painel lateral por cima da lista, sem perder os filtros. Esc fecha, as setas
 * trocam para o pedido anterior ou seguinte da página, e o status muda sozinho pelo tempo real.
 */
export function PainelDoPedido() {
  const { id = '' } = useParams();
  const { ids, irPara, fechar } = useOutletContext<ContextoDaLista>();
  const consulta = usePedido(id);
  const posicao = ids.indexOf(id);
  const anterior = posicao > 0 ? ids[posicao - 1] : undefined;
  const proximo = posicao >= 0 ? ids[posicao + 1] : undefined;
  // 404 é resposta definitiva (inexistente ou de outra conta): tentar de novo não muda nada.
  const definitivo = consulta.error instanceof ErroDaApi && consulta.error.status === 404;

  return (
    <DetailPanel
      aoFechar={fechar}
      titulo={
        <>
          <h2 className={estilos.titulo}>Pedido {numeroDoPedido(id)}</h2>
          {consulta.data && <SeloDeStatus status={consulta.data.status} />}
        </>
      }
      navegacao={{
        anterior: anterior ? () => irPara(anterior) : null,
        proximo: proximo ? () => irPara(proximo) : null,
        rotuloAnterior: 'Ir para o pedido anterior',
        rotuloProximo: 'Ir para o próximo pedido',
      }}
    >
      {consulta.data ? (
        <Dados pedido={consulta.data} />
      ) : consulta.isError ? (
        <ErrorState
          mensagem={textoDoErro(consulta.error)}
          aoTentarDeNovo={definitivo ? undefined : () => void consulta.refetch()}
          tentando={consulta.isFetching}
        />
      ) : (
        <Carregando />
      )}
    </DetailPanel>
  );
}
