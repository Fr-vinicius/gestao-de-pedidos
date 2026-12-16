import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http as rede, HttpResponse } from 'msw';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';
import { streamDeTeste } from '@/shared/testes/stream';

import { eventoDeStatus, PEDIDOS, renderizarPedidos, servirApi } from './cenarioDeTeste';

usarServidorDeTeste();

afterEach(() => {
  vi.useRealTimers();
});

const PENDENTE = PEDIDOS[0] as (typeof PEDIDOS)[0];
const AVISO = 'Atualização em tempo real pausada. Consultando a cada 3 segundos.';

function linhaDo(numero: string): HTMLElement {
  return screen.getByRole('link', { name: numero }).closest('tr') as HTMLElement;
}

describe('tempo real dos pedidos', () => {
  it('o aviso de status muda a linha sem recarregar, atualiza os cards e mostra o toast', async () => {
    const { stream, pedidas } = servirApi();
    let resumo = { pendente: 1, processando: 0, finalizado: 2 };
    servidor.use(rede.get('/api/orders/summary', () => HttpResponse.json(resumo)));
    renderizarPedidos('/pedidos');
    await screen.findByRole('button', { name: 'Pendentes 1' });
    const consultasAntes = pedidas.length;

    resumo = { pendente: 0, processando: 1, finalizado: 2 };
    stream.enviar(eventoDeStatus(PENDENTE, 'Pendente', 'Processando'));

    await waitFor(() =>
      expect(within(linhaDo('#1A6B90')).getByText('Processando')).toBeInTheDocument(),
    );
    expect(await screen.findByRole('button', { name: 'Processando 1' })).toBeInTheDocument();
    const toast = screen.getByRole('button', { name: /Pedido #1A6B90 · Processando/ });
    expect(toast).toHaveTextContent('Maria Souza · Curso de Excel');
    // A linha mudou pelo aviso, sem consultar a lista de novo.
    expect(pedidas).toHaveLength(consultasAntes);
  });

  it('clicar no toast abre o detalhe, que acompanha as mudanças com o histórico', async () => {
    // A API simulada acompanha o worker: o detalhe consultado já vem com o status do momento.
    const pedido = { ...PENDENTE };
    const { stream } = servirApi({ pedidos: [pedido] });
    const usuario = userEvent.setup();
    const { router } = renderizarPedidos('/pedidos?busca=maria');
    await screen.findByRole('link', { name: '#1A6B90' });
    pedido.status = 'Processando';
    stream.enviar(eventoDeStatus(PENDENTE, 'Pendente', 'Processando'));

    await usuario.click(
      await screen.findByRole('button', { name: /Pedido #1A6B90 · Processando/ }),
    );

    expect(router.state.location.pathname).toBe(`/pedidos/${PENDENTE.id}`);
    expect(router.state.location.search).toBe('?busca=maria');
    const painel = await screen.findByRole('dialog', { name: /Pedido #1A6B90/ });
    stream.enviar(eventoDeStatus(PENDENTE, 'Processando', 'Finalizado'));
    await waitFor(() =>
      expect(
        within(painel)
          .getAllByRole('listitem')
          .map((item) => item.textContent),
      ).toEqual([
        expect.stringMatching(/^Pendente/),
        expect.stringMatching(/^Processando/),
        expect.stringMatching(/^Finalizado/),
      ]),
    );
    expect(within(painel).getAllByText('Finalizado')[0]).toBeInTheDocument();
  });

  it('aviso fora do formato é ignorado', async () => {
    const { stream } = servirApi();
    renderizarPedidos('/pedidos');
    await screen.findByRole('link', { name: '#1A6B90' });

    stream.enviar('event: status\ndata: {"pedido_id":1}\n\n');
    stream.enviar('event: outro\ndata: {}\n\n');
    stream.enviar(eventoDeStatus(PENDENTE, 'Pendente', 'Processando'));

    expect(await screen.findAllByRole('status')).toHaveLength(1);
  });

  it('com o stream fora, avisa e consulta a cada 3 segundos; ao reconectar, some o aviso e consulta tudo', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    const { pedidas } = servirApi();
    let streamFora = true;
    let consultasAoReconectar = -1;
    servidor.use(
      rede.get('/api/orders/stream', () => {
        if (streamFora) {
          return HttpResponse.error();
        }
        consultasAoReconectar = pedidas.length;
        return streamDeTeste().resposta();
      }),
    );
    renderizarPedidos('/pedidos');

    expect(await screen.findByText(AVISO)).toBeInTheDocument();
    await screen.findByRole('link', { name: '#1A6B90' });
    const antes = pedidas.length;
    await vi.advanceTimersByTimeAsync(3000);
    await waitFor(() => expect(pedidas.length).toBe(antes + 1));
    await vi.advanceTimersByTimeAsync(3000);
    await waitFor(() => expect(pedidas.length).toBe(antes + 2));

    streamFora = false;
    await vi.advanceTimersByTimeAsync(15_000);

    await waitFor(() => expect(screen.queryByText(AVISO)).not.toBeInTheDocument());
    // Consulta completa ao reconectar, sem esperar o relógio; depois, a consulta periódica para.
    await waitFor(() => expect(pedidas.length).toBe(consultasAoReconectar + 1));
    const depoisDeReconectar = pedidas.length;
    await vi.advanceTimersByTimeAsync(9000);
    expect(pedidas.length).toBe(depoisDeReconectar);
  });
});
