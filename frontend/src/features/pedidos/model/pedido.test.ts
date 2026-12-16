import { describe, expect, it } from 'vitest';

import { avisoDaMudanca } from './avisos';
import {
  comMudanca,
  detalheComMudanca,
  type MudancaDeStatus,
  numeroDoPedido,
  type PedidoDetalhado,
  totalDoResumo,
} from './pedido';

const ID = '0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90';

const PEDIDO: PedidoDetalhado = {
  id: ID,
  cliente: 'Maria Souza',
  produto: 'Curso de Excel',
  clienteId: 'c1',
  produtoId: 'p1',
  valor: 249.9,
  status: 'Pendente',
  dataCriacao: new Date('2026-12-17T14:32:05.000Z'),
  historico: [
    {
      statusAnterior: null,
      statusNovo: 'Pendente',
      ocorridoEm: new Date('2026-12-17T14:32:05.000Z'),
    },
  ],
};

const PROCESSANDO: MudancaDeStatus = {
  pedidoId: ID,
  statusAnterior: 'Pendente',
  statusNovo: 'Processando',
  ocorridoEm: new Date('2026-12-17T14:32:06.000Z'),
  cliente: 'Maria Souza',
  produto: 'Curso de Excel',
};

describe('pedido', () => {
  it('o número curto são os 6 últimos hexadecimais do id, em maiúsculas', () => {
    expect(numeroDoPedido(ID)).toBe('#1A6B90');
  });

  it('o total do resumo soma os três status', () => {
    expect(totalDoResumo({ Pendente: 2, Processando: 1, Finalizado: 9 })).toBe(12);
  });

  it('o aviso muda o status só do pedido dele, e só para a frente', () => {
    expect(comMudanca(PEDIDO, PROCESSANDO).status).toBe('Processando');
    expect(comMudanca({ ...PEDIDO, id: 'outro' }, PROCESSANDO).status).toBe('Pendente');
    expect(comMudanca({ ...PEDIDO, status: 'Finalizado' }, PROCESSANDO).status).toBe('Finalizado');
  });

  it('no detalhe, o aviso entra no histórico uma vez só', () => {
    const uma = detalheComMudanca(PEDIDO, PROCESSANDO);
    const duas = detalheComMudanca(uma, PROCESSANDO);

    expect(uma.status).toBe('Processando');
    expect(duas.historico.map((alteracao) => alteracao.statusNovo)).toEqual([
      'Pendente',
      'Processando',
    ]);
  });

  it('o texto do toast de status', () => {
    expect(avisoDaMudanca(PROCESSANDO)).toEqual({
      titulo: 'Pedido #1A6B90 · Processando',
      descricao: 'Maria Souza · Curso de Excel',
      ponto: 'accent',
    });
  });
});
