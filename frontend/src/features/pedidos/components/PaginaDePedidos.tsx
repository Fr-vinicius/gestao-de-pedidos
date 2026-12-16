import { Plus } from 'lucide-react';
import { useEffect, useMemo, useRef, useState } from 'react';
import { Outlet, useLocation, useNavigate, useParams, useSearchParams } from 'react-router';

import { ESPERA_DA_BUSCA_MS } from '@/shared/hooks/useDebounce';
import { formatarNumero } from '@/shared/lib/formatadores';
import { textoDoErro } from '@/shared/model/erroDaApi';
import { Alert } from '@/shared/ui/Alert/Alert';
import { AcaoDaPagina } from '@/shared/ui/AppShell/AcaoDaPagina';
import { Button } from '@/shared/ui/Button/Button';
import { EmptyState } from '@/shared/ui/EmptyState/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState/ErrorState';
import { PageHeader } from '@/shared/ui/PageHeader/PageHeader';
import { Pagination } from '@/shared/ui/Pagination/Pagination';
import { SearchInput } from '@/shared/ui/SearchInput/SearchInput';
import { Select } from '@/shared/ui/Select/Select';

import { useSituacaoDoTempoReal } from '../hooks/tempoReal';
import { useListaDePedidos } from '../hooks/usePedidos';
import {
  type FiltroDePedidos,
  filtroDaUrl,
  parametrosDoFiltro,
  proximaOrdem,
  temFiltro,
} from '../model/filtro';
import { STATUS_DO_PEDIDO, type StatusDoPedido } from '../model/pedido';
import { CardsDeResumo } from './CardsDeResumo';
import { idDoLinkDoPedido } from './idDoLinkDoPedido';
import estilos from './PaginaDePedidos.module.css';
import { TabelaDePedidos } from './TabelaDePedidos';

/** O que a lista passa ao painel de detalhe aberto por cima dela. */
export interface ContextoDaLista {
  /** Os pedidos da página, em ordem: as setas do painel andam por eles. */
  ids: string[];
  irPara: (id: string) => void;
  fechar: () => void;
}

const OPCOES_DE_STATUS = [
  { valor: '', rotulo: 'Todos os status' },
  ...STATUS_DO_PEDIDO.map((status) => ({ valor: status, rotulo: status })),
] as const;

function textoDoVazio(filtro: FiltroDePedidos): string {
  if (filtro.busca) {
    return `Nenhum pedido encontrado para "${filtro.busca}".`;
  }
  return `Nenhum pedido com o status ${filtro.status ?? ''}.`;
}

export function PaginaDePedidos() {
  const [parametros, setParametros] = useSearchParams();
  const filtro = useMemo(() => filtroDaUrl(parametros), [parametros]);
  const { id: aberto = null } = useParams();
  const navegar = useNavigate();
  const local = useLocation();
  const situacao = useSituacaoDoTempoReal();
  const lista = useListaDePedidos(filtro);
  const search = parametros.size > 0 ? `?${parametros.toString()}` : '';
  // O pedido que acabou de ser criado, para a linha dele ganhar o destaque que se apaga.
  const criado = (local.state as { pedidoCriado?: string } | null)?.pedidoCriado ?? null;

  // A busca digitada vai para a URL depois da espera da busca. Se a URL mudar por fora (voltar,
  // limpar filtros), o campo acompanha.
  const [textoDaBusca, setTextoDaBusca] = useState(filtro.busca);
  const [buscaEnviada, setBuscaEnviada] = useState(filtro.busca);
  const relogioDaBusca = useRef<ReturnType<typeof setTimeout> | undefined>(undefined);
  if (filtro.busca !== buscaEnviada) {
    setBuscaEnviada(filtro.busca);
    setTextoDaBusca(filtro.busca);
  }

  useEffect(() => () => clearTimeout(relogioDaBusca.current), []);

  // Fechado o painel (Esc, Fechar ou o voltar do navegador), o foco volta ao pedido que estava aberto.
  const ultimoAberto = useRef<string | null>(null);
  useEffect(() => {
    if (aberto) {
      ultimoAberto.current = aberto;
    } else if (ultimoAberto.current) {
      document.getElementById(idDoLinkDoPedido(ultimoAberto.current))?.focus();
      ultimoAberto.current = null;
    }
  }, [aberto]);

  function atualizar(mudanca: Partial<FiltroDePedidos>, opcoes: { substituir?: boolean } = {}) {
    setParametros((atuais) => parametrosDoFiltro({ ...filtroDaUrl(atuais), ...mudanca }), {
      replace: opcoes.substituir ?? false,
      preventScrollReset: true,
    });
  }

  function buscar(texto: string) {
    setTextoDaBusca(texto);
    clearTimeout(relogioDaBusca.current);
    relogioDaBusca.current = setTimeout(() => {
      setBuscaEnviada(texto.trim());
      atualizar({ busca: texto.trim(), pagina: 1 }, { substituir: true });
    }, ESPERA_DA_BUSCA_MS);
  }

  const filtrarPorStatus = (status: StatusDoPedido | null) => atualizar({ status, pagina: 1 });
  const pedidos = lista.data?.pedidos ?? null;
  const contexto: ContextoDaLista = {
    ids: pedidos?.map((pedido) => pedido.id) ?? [],
    // Trocar de pedido substitui o endereço e mantém de onde o painel veio.
    irPara: (id) => navegar({ pathname: id, search }, { replace: true, state: local.state }),
    // Aberto pela lista, fechar é voltar no histórico; aberto por link direto, é trocar o endereço.
    fechar: () => {
      if ((local.state as { daLista?: boolean } | null)?.daLista) {
        void navegar(-1);
      } else {
        void navegar({ pathname: '.', search }, { replace: true });
      }
    },
  };

  return (
    <>
      <PageHeader titulo="Pedidos" />
      <AcaoDaPagina>
        <Button icone={Plus} onClick={() => navegar('novo', { state: { lista: search } })}>
          Novo pedido
        </Button>
      </AcaoDaPagina>

      <div className={estilos.conteudo}>
        {situacao === 'pausado' && (
          <Alert tom="warning">
            Atualização em tempo real pausada. Consultando a cada 3 segundos.
          </Alert>
        )}

        <CardsDeResumo status={filtro.status} aoFiltrar={filtrarPorStatus} />

        <div className={estilos.filtros}>
          <SearchInput
            rotulo="Buscar por cliente ou produto"
            placeholder="Buscar por cliente ou produto"
            valor={textoDaBusca}
            aoMudar={buscar}
          />
          <Select
            rotulo="Status"
            rotuloOculto
            opcoes={OPCOES_DE_STATUS}
            valor={filtro.status ?? ''}
            aoMudar={(valor) => filtrarPorStatus(valor === '' ? null : valor)}
          />
        </div>

        <section className={estilos.lista} aria-label="Lista de pedidos">
          {lista.isError && !lista.data ? (
            <div className={estilos.blocoComErro}>
              <ErrorState
                mensagem={`Não foi possível carregar os pedidos. ${textoDoErro(lista.error)}`}
                aoTentarDeNovo={() => void lista.refetch()}
                tentando={lista.isFetching}
              />
            </div>
          ) : pedidos?.length === 0 ? (
            <div className={estilos.blocoVazio}>
              {temFiltro(filtro) ? (
                <EmptyState
                  titulo={textoDoVazio(filtro)}
                  descricao="Conferir a busca ou o status escolhido."
                  acao={
                    <Button variante="outline" onClick={() => setParametros(new URLSearchParams())}>
                      Limpar filtros
                    </Button>
                  }
                />
              ) : (
                <EmptyState
                  titulo="Nenhum pedido ainda."
                  descricao="Pedidos novos aparecem aqui assim que são criados."
                  acao={
                    <Button icone={Plus} onClick={() => navegar('novo')}>
                      Criar pedido
                    </Button>
                  }
                />
              )}
            </div>
          ) : (
            <>
              <p className={estilos.contagem} aria-live="polite">
                {lista.data
                  ? `${formatarNumero(lista.data.total)} ${lista.data.total === 1 ? 'pedido' : 'pedidos'}`
                  : 'Carregando pedidos…'}
                {lista.isPlaceholderData && (
                  <span className={estilos.atualizando}>Atualizando…</span>
                )}
              </p>
              <TabelaDePedidos
                pedidos={pedidos}
                atualizando={lista.isPlaceholderData}
                ordem={filtro.ordem}
                aoOrdenar={(campo) =>
                  atualizar({ ordem: proximaOrdem(filtro.ordem, campo), pagina: 1 })
                }
                aberto={aberto}
                criado={criado}
                search={search}
                aoAbrir={(id) => navegar({ pathname: id, search }, { state: { daLista: true } })}
              />
              {lista.data && (
                <Pagination
                  pagina={filtro.pagina}
                  tamanho={filtro.tamanho}
                  total={lista.data.total}
                  aoMudar={(pagina) => atualizar({ pagina })}
                />
              )}
            </>
          )}
        </section>
      </div>

      <Outlet context={contexto} />
    </>
  );
}
