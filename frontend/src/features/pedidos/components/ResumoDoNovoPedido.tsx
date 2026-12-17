import { useId } from 'react';

import { formatarMoeda } from '@/shared/lib/formatadores';
import type { EscolhaDeCadastro } from '@/shared/model/escolhaDeCadastro';

import estilos from './PaginaDeNovoPedido.module.css';

interface ResumoDoNovoPedidoProps {
  cliente: EscolhaDeCadastro | null;
  produto: EscolhaDeCadastro | null;
  valor: number | null;
}

const SEM_DADO = '—';

function nomeDa(escolha: EscolhaDeCadastro | null): string {
  return escolha?.nome.trim() || SEM_DADO;
}

/** O pedido como vai ser criado, enquanto o formulário é preenchido. */
export function ResumoDoNovoPedido({ cliente, produto, valor }: ResumoDoNovoPedidoProps) {
  const idDoTitulo = useId();
  const linhas = [
    { rotulo: 'Cliente', texto: nomeDa(cliente) },
    { rotulo: 'Produto', texto: nomeDa(produto) },
    { rotulo: 'Valor', texto: valor === null ? SEM_DADO : formatarMoeda(valor) },
  ];

  return (
    <aside className={estilos.resumo} aria-labelledby={idDoTitulo}>
      <h2 id={idDoTitulo} className={estilos.tituloDoResumo}>
        Resumo
      </h2>
      <dl className={estilos.linhas}>
        {linhas.map(({ rotulo, texto }) => (
          <div key={rotulo} className={estilos.linha}>
            <dt>{rotulo}</dt>
            <dd>{texto}</dd>
          </div>
        ))}
      </dl>
    </aside>
  );
}
