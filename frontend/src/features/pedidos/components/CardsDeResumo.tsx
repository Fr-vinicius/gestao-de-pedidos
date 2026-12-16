import { formatarNumero } from '@/shared/lib/formatadores';
import { textoDoErro } from '@/shared/model/erroDaApi';
import { ErrorState } from '@/shared/ui/ErrorState/ErrorState';
import { KpiCard } from '@/shared/ui/KpiCard/KpiCard';

import { useResumoDePedidos } from '../hooks/usePedidos';
import { type StatusDoPedido, totalDoResumo } from '../model/pedido';
import estilos from './PaginaDePedidos.module.css';

interface CardsDeResumoProps {
  status: StatusDoPedido | null;
  aoFiltrar: (status: StatusDoPedido | null) => void;
}

const CARDS: { status: StatusDoPedido; rotulo: string }[] = [
  { status: 'Pendente', rotulo: 'Pendentes' },
  { status: 'Processando', rotulo: 'Processando' },
  { status: 'Finalizado', rotulo: 'Finalizados' },
];

/** A contagem por status, que também filtra a lista: clicar no card aplica o status dele. */
export function CardsDeResumo({ status, aoFiltrar }: CardsDeResumoProps) {
  const resumo = useResumoDePedidos();

  if (resumo.isError && !resumo.data) {
    return (
      <div className={estilos.blocoComErro}>
        <ErrorState
          mensagem={`Não foi possível carregar a contagem. ${textoDoErro(resumo.error)}`}
          aoTentarDeNovo={() => void resumo.refetch()}
          tentando={resumo.isFetching}
        />
      </div>
    );
  }

  const valor = (numero: number | undefined) =>
    numero === undefined ? null : formatarNumero(numero);
  return (
    <div className={estilos.cards} role="group" aria-label="Contagem por status">
      <KpiCard
        rotulo="Total"
        valor={valor(resumo.data && totalDoResumo(resumo.data))}
        selecionado={status === null}
        aoEscolher={() => aoFiltrar(null)}
      />
      {CARDS.map((card) => (
        <KpiCard
          key={card.status}
          rotulo={card.rotulo}
          valor={valor(resumo.data?.[card.status])}
          ponto={<span className={estilos[`ponto${card.status}`]} aria-hidden="true" />}
          selecionado={status === card.status}
          aoEscolher={() => aoFiltrar(status === card.status ? null : card.status)}
        />
      ))}
    </div>
  );
}
