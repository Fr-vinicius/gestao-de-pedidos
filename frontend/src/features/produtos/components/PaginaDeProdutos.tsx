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

import { useListaDeProdutos } from '../hooks/useProdutos';
import { type Produto, ORDENACAO_DE_PRODUTOS } from '../model/produto';
import estilos from './Cadastros.module.css';
import { ExclusaoDeProduto } from './ExclusaoDeProduto';
import { ModalDeProduto } from './ModalDeProduto';
import { type Destaque, TabelaDeProdutos } from './TabelaDeProdutos';

/** O modal aberto: o cadastro, ou a alteração do produto da linha. */
type Edicao = { produto: Produto | null } | null;

export function PaginaDeProdutos() {
  const { filtro, busca, ordenar, irParaPagina, limpar } = useFiltroDaLista(ORDENACAO_DE_PRODUTOS);
  const lista = useListaDeProdutos(filtro);
  const { mostrar } = useToast();
  const [edicao, setEdicao] = useState<Edicao>(null);
  const [exclusao, setExclusao] = useState<Produto | null>(null);
  const [destaque, setDestaque] = useState<Destaque | null>(null);
  const dados = lista.data;

  // Excluído o último produto da última página, a lista volta para a página que ainda tem item.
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

  function aoSalvar(produto: Produto) {
    mostrar({ tom: 'neutro', titulo: edicao?.produto ? 'Produto alterado' : 'Produto criado' });
    setDestaque((atual) => ({ id: produto.id, versao: (atual?.versao ?? 0) + 1 }));
    setEdicao(null);
  }

  const novo = () => setEdicao({ produto: null });

  return (
    <>
      <PageHeader
        titulo="Produtos"
        acao={
          <Button icone={Plus} onClick={novo}>
            Novo produto
          </Button>
        }
      />

      <div className={estilos.conteudo}>
        <div className={estilos.busca}>
          <SearchInput
            rotulo="Buscar produto por nome"
            placeholder="Buscar produto por nome"
            valor={busca.texto}
            aoMudar={busca.buscar}
          />
        </div>

        <ListaPaginada
          rotulo="Lista de produtos"
          contagem={
            dados
              ? `${formatarNumero(dados.total)} ${dados.total === 1 ? 'produto' : 'produtos'}`
              : 'Carregando produtos…'
          }
          atualizando={lista.isPlaceholderData}
          erro={
            lista.isError && !dados
              ? {
                  mensagem: `Não foi possível carregar os produtos. ${textoDoErro(lista.error)}`,
                  aoTentarDeNovo: () => void lista.refetch(),
                  tentando: lista.isFetching,
                }
              : null
          }
          vazio={
            dados?.total !== 0 ? null : filtro.busca ? (
              <EmptyState
                titulo={`Nenhum produto encontrado para "${filtro.busca}".`}
                descricao="Conferir o nome buscado."
                acao={
                  <Button variante="outline" onClick={limpar}>
                    Limpar filtros
                  </Button>
                }
              />
            ) : (
              <EmptyState
                titulo="Nenhum produto ainda."
                descricao="Produtos aparecem aqui ao serem cadastrados ou ao entrarem num pedido."
                acao={
                  <Button icone={Plus} onClick={novo}>
                    Cadastrar produto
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
          <TabelaDeProdutos
            produtos={dados?.itens ?? null}
            atualizando={lista.isPlaceholderData}
            destaque={destaque}
            ordem={filtro.ordem}
            aoOrdenar={ordenar}
            aoEditar={(produto) => setEdicao({ produto })}
            aoExcluir={setExclusao}
          />
        </ListaPaginada>
      </div>

      {edicao && (
        <ModalDeProduto
          produto={edicao.produto}
          aoFechar={() => setEdicao(null)}
          aoSalvar={aoSalvar}
        />
      )}
      {exclusao && <ExclusaoDeProduto produto={exclusao} aoFechar={() => setExclusao(null)} />}
    </>
  );
}
