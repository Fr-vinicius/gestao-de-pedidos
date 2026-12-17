import { Plus } from 'lucide-react';
import { useEffect, useState } from 'react';

import { useFiltroDaLista } from '@/shared/hooks/useFiltroDaLista';
import { formatarNumero } from '@/shared/lib/formatadores';
import { textoDoErro } from '@/shared/model/erroDaApi';
import { ultimaPagina } from '@/shared/model/filtroDaLista';
import { Button } from '@/shared/ui/Button/Button';
import { EmptyState } from '@/shared/ui/EmptyState/EmptyState';
import { ListaPaginada } from '@/shared/ui/ListaPaginada/ListaPaginada';
import { PageHeader } from '@/shared/ui/PageHeader/PageHeader';
import { SearchInput } from '@/shared/ui/SearchInput/SearchInput';
import { useToast } from '@/shared/ui/Toast/useToast';

import { useListaDeClientes } from '../hooks/useClientes';
import { type Cliente, ORDENACAO_DE_CLIENTES } from '../model/cliente';
import estilos from './Cadastros.module.css';
import { ExclusaoDeCliente } from './ExclusaoDeCliente';
import { ModalDeCliente } from './ModalDeCliente';
import { type Destaque, TabelaDeClientes } from './TabelaDeClientes';

/** O modal aberto: o cadastro, ou a alteração do cliente da linha. */
type Edicao = { cliente: Cliente | null } | null;

export function PaginaDeClientes() {
  const { filtro, busca, ordenar, irParaPagina, limpar } = useFiltroDaLista(ORDENACAO_DE_CLIENTES);
  const lista = useListaDeClientes(filtro);
  const { mostrar } = useToast();
  const [edicao, setEdicao] = useState<Edicao>(null);
  const [exclusao, setExclusao] = useState<Cliente | null>(null);
  const [destaque, setDestaque] = useState<Destaque | null>(null);
  const dados = lista.data;

  // Excluído o último cliente da última página, a lista volta para a página que ainda tem item.
  const paginaComItem =
    dados &&
    !lista.isPlaceholderData &&
    dados.itens.length === 0 &&
    dados.total > 0 &&
    filtro.pagina > 1
      ? ultimaPagina(dados.total, filtro.tamanho)
      : null;
  useEffect(() => {
    if (paginaComItem !== null) {
      irParaPagina(paginaComItem, { substituir: true });
    }
  });

  function aoSalvar(cliente: Cliente) {
    mostrar({ tom: 'neutro', titulo: edicao?.cliente ? 'Cliente alterado' : 'Cliente criado' });
    setDestaque((atual) => ({ id: cliente.id, versao: (atual?.versao ?? 0) + 1 }));
    setEdicao(null);
  }

  const novo = () => setEdicao({ cliente: null });

  return (
    <>
      <PageHeader
        titulo="Clientes"
        acao={
          <Button icone={Plus} onClick={novo}>
            Novo cliente
          </Button>
        }
      />

      <div className={estilos.conteudo}>
        <div className={estilos.busca}>
          <SearchInput
            rotulo="Buscar cliente por nome"
            placeholder="Buscar cliente por nome"
            valor={busca.texto}
            aoMudar={busca.buscar}
          />
        </div>

        <ListaPaginada
          rotulo="Lista de clientes"
          contagem={
            dados
              ? `${formatarNumero(dados.total)} ${dados.total === 1 ? 'cliente' : 'clientes'}`
              : 'Carregando clientes…'
          }
          atualizando={lista.isPlaceholderData}
          erro={
            lista.isError && !dados
              ? {
                  mensagem: `Não foi possível carregar os clientes. ${textoDoErro(lista.error)}`,
                  aoTentarDeNovo: () => void lista.refetch(),
                  tentando: lista.isFetching,
                }
              : null
          }
          vazio={
            dados?.total !== 0 ? null : filtro.busca ? (
              <EmptyState
                titulo={`Nenhum cliente encontrado para "${filtro.busca}".`}
                descricao="Conferir o nome buscado."
                acao={
                  <Button variante="outline" onClick={limpar}>
                    Limpar filtros
                  </Button>
                }
              />
            ) : (
              <EmptyState
                titulo="Nenhum cliente ainda."
                descricao="Clientes aparecem aqui ao serem cadastrados ou ao entrarem num pedido."
                acao={
                  <Button icone={Plus} onClick={novo}>
                    Cadastrar cliente
                  </Button>
                }
              />
            )
          }
          paginacao={
            dados
              ? {
                  pagina: filtro.pagina,
                  tamanho: filtro.tamanho,
                  total: dados.total,
                  aoMudar: irParaPagina,
                }
              : null
          }
        >
          <TabelaDeClientes
            clientes={dados?.itens ?? null}
            atualizando={lista.isPlaceholderData}
            destaque={destaque}
            ordem={filtro.ordem}
            aoOrdenar={ordenar}
            aoEditar={(cliente) => setEdicao({ cliente })}
            aoExcluir={setExclusao}
          />
        </ListaPaginada>
      </div>

      {edicao && (
        <ModalDeCliente
          cliente={edicao.cliente}
          aoFechar={() => setEdicao(null)}
          aoSalvar={aoSalvar}
        />
      )}
      {exclusao && <ExclusaoDeCliente cliente={exclusao} aoFechar={() => setExclusao(null)} />}
    </>
  );
}
