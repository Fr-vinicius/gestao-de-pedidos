import { http as rede, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';

import { ErroDaApi } from '@/shared/model/erroDaApi';
import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { FILTRO_PADRAO } from '../model/filtro';
import {
  caminhoDaLista,
  corpoDoNovoPedido,
  falhaAoCriar,
  mudancaDoEvento,
  paginaDaResposta,
  pedidosApi,
} from './pedidosApi';

usarServidorDeTeste();

const DTO = {
  id: '0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90',
  cliente: 'Maria Souza',
  produto: 'Curso de Excel',
  cliente_id: '0193f6a3-0000-7000-8000-000000000001',
  produto_id: '0193f6a4-0000-7000-8000-000000000001',
  valor: 249.9,
  status: 'Pendente',
  data_criacao: '2026-12-17T14:32:05.000Z',
};

const PEDIDO = {
  id: DTO.id,
  cliente: 'Maria Souza',
  produto: 'Curso de Excel',
  clienteId: DTO.cliente_id,
  produtoId: DTO.produto_id,
  valor: 249.9,
  status: 'Pendente',
  dataCriacao: new Date('2026-12-17T14:32:05.000Z'),
};

const CABECALHOS = { 'X-Total-Count': '54', 'X-Pagina': '2', 'X-Tamanho': '20' };

describe('pedidosApi: leitura', () => {
  it('a lista vira modelo, com os totais dos headers', () => {
    expect(paginaDaResposta([DTO], new Headers(CABECALHOS))).toEqual({
      pedidos: [PEDIDO],
      total: 54,
      pagina: 2,
      tamanho: 20,
    });
  });

  it('lista sem os headers de paginação ou fora do formato é recusada', () => {
    expect(() => paginaDaResposta([DTO], new Headers())).toThrow();
    expect(() =>
      paginaDaResposta([{ ...DTO, status: 'pendente' }], new Headers(CABECALHOS)),
    ).toThrow();
  });

  it('o caminho da lista leva página, tamanho, ordem com o nome da API e os filtros', () => {
    expect(caminhoDaLista(FILTRO_PADRAO)).toBe(
      '/orders?pagina=1&tamanho=20&ordem=data_criacao%3Adesc',
    );
    expect(
      caminhoDaLista({
        ...FILTRO_PADRAO,
        status: 'Finalizado',
        busca: 'maria souza',
        ordem: { campo: 'cliente', direcao: 'asc' },
      }),
    ).toBe('/orders?pagina=1&tamanho=20&ordem=cliente%3Aasc&status=Finalizado&busca=maria+souza');
  });

  it('o detalhe traz o histórico com datas, e o resumo vira a contagem por status', async () => {
    servidor.use(
      rede.get('/api/orders/summary', () =>
        HttpResponse.json({ pendente: 2, processando: 1, finalizado: 9 }),
      ),
      rede.get('/api/orders/:id', () =>
        HttpResponse.json({
          ...DTO,
          historico: [
            { status_anterior: null, status_novo: 'Pendente', ocorrido_em: DTO.data_criacao },
          ],
        }),
      ),
    );

    await expect(pedidosApi.resumir()).resolves.toEqual({
      Pendente: 2,
      Processando: 1,
      Finalizado: 9,
    });
    await expect(pedidosApi.obter(DTO.id)).resolves.toEqual({
      ...PEDIDO,
      historico: [
        { statusAnterior: null, statusNovo: 'Pendente', ocorridoEm: new Date(DTO.data_criacao) },
      ],
    });
  });
});

describe('pedidosApi: criação', () => {
  it('a escolha da lista vai pelo id e o texto digitado pelo nome, nunca os dois', () => {
    expect(
      corpoDoNovoPedido({
        cliente: { tipo: 'existente', id: 'c1', nome: 'Maria Souza' },
        produto: { tipo: 'texto', nome: 'Teclado' },
        valor: 89.9,
      }),
    ).toEqual({ cliente_id: 'c1', produto: 'Teclado', valor: 89.9 });
    expect(
      corpoDoNovoPedido({
        cliente: { tipo: 'texto', nome: 'Pedro' },
        produto: { tipo: 'existente', id: 'p1', nome: 'Curso' },
        valor: 10,
      }),
    ).toEqual({ cliente: 'Pedro', produto_id: 'p1', valor: 10 });
  });

  it('envia a Idempotency-Key e devolve o pedido criado', async () => {
    let chave: string | null = null;
    servidor.use(
      rede.post('/api/orders', ({ request }) => {
        chave = request.headers.get('Idempotency-Key');
        return HttpResponse.json(DTO, { status: 201 });
      }),
    );

    const criado = await pedidosApi.criar(
      {
        cliente: { tipo: 'existente', id: 'c1', nome: 'Maria' },
        produto: { tipo: 'existente', id: 'p1', nome: 'Curso' },
        valor: 249.9,
      },
      'chave-do-teste',
    );

    expect(chave).toBe('chave-do-teste');
    expect(criado).toEqual(PEDIDO);
  });
});

describe('falhaAoCriar', () => {
  it('erros de validação vão para o campo pelo nome do JSON', () => {
    const erro = new ErroDaApi({
      status: 400,
      titulo: 'Dados inválidos.',
      erros: {
        valor: ['Valor deve ser maior que zero.'],
        cliente: ['Cliente informado de duas formas. Enviar só cliente ou só cliente_id.'],
        produto_id: ['Campo obrigatório.'],
      },
    });

    expect(falhaAoCriar(erro)).toEqual({
      erros: {
        valor: 'Valor deve ser maior que zero.',
        cliente: 'Cliente informado de duas formas. Enviar só cliente ou só cliente_id.',
        produto: 'Campo obrigatório.',
      },
      ambiguidade: null,
      geral: null,
    });
  });

  it('cadastro por id não encontrado vai para o campo dele', () => {
    const erro = new ErroDaApi({
      status: 404,
      titulo: 'Cliente não encontrado.',
      codigo: 'cliente.nao_encontrado',
    });

    expect(falhaAoCriar(erro).erros).toEqual({ cliente: 'Cliente não encontrado.' });
  });

  it('nome ambíguo traz os candidatos no formato da tela e o erro do campo', () => {
    const erro = new ErroDaApi({
      status: 422,
      titulo: 'Mais de um produto com esse nome.',
      codigo: 'pedido.produto_ambiguo',
      corpo: {
        title: 'Mais de um produto com esse nome.',
        campo: 'produto',
        candidatos: [
          { id: 'p1', nome: 'Curso', preco: 10, criado_em: '2026-12-10T13:00:00.000Z' },
          { id: 'p2', nome: 'Curso', preco: 20, criado_em: '2026-12-11T13:00:00.000Z' },
        ],
      },
    });

    expect(falhaAoCriar(erro)).toEqual({
      erros: { produto: 'Mais de um produto com esse nome. Selecionar o produto na lista.' },
      ambiguidade: {
        campo: 'produto',
        candidatos: [
          { id: 'p1', nome: 'Curso', preco: 10, criadoEm: new Date('2026-12-10T13:00:00.000Z') },
          { id: 'p2', nome: 'Curso', preco: 20, criadoEm: new Date('2026-12-11T13:00:00.000Z') },
        ],
      },
      geral: null,
    });
  });

  it('o resto é erro geral, com o texto da API', () => {
    const chave = new ErroDaApi({
      status: 422,
      titulo: 'Idempotency-Key já usada em outra requisição. Gerar uma chave nova.',
      codigo: 'idempotencia.chave_reutilizada',
    });

    expect(falhaAoCriar(chave)).toEqual({
      erros: {},
      ambiguidade: null,
      geral: 'Idempotency-Key já usada em outra requisição. Gerar uma chave nova.',
    });
    expect(falhaAoCriar(new Error('x')).geral).toBe(
      'Erro inesperado. Tentar novamente em instantes.',
    );
  });
});

describe('mudancaDoEvento', () => {
  it('lê o evento status do stream', () => {
    const dados = JSON.stringify({
      event_type: 'OrderStatusChanged',
      pedido_id: DTO.id,
      status_anterior: 'Pendente',
      status_novo: 'Processando',
      ocorrido_em: '2026-12-17T14:32:06.000Z',
      cliente_nome: 'Maria Souza',
      produto_nome: 'Curso de Excel',
    });

    expect(mudancaDoEvento(dados)).toEqual({
      pedidoId: DTO.id,
      statusAnterior: 'Pendente',
      statusNovo: 'Processando',
      ocorridoEm: new Date('2026-12-17T14:32:06.000Z'),
      cliente: 'Maria Souza',
      produto: 'Curso de Excel',
    });
  });

  it('evento ilegível ou fora do formato é ignorado', () => {
    expect(mudancaDoEvento('não é json')).toBeNull();
    expect(mudancaDoEvento('{"pedido_id":"p1","status_novo":"Outro"}')).toBeNull();
  });
});
