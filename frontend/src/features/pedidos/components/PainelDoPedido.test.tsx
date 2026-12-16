import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';

import { formatarDataComSegundos } from '@/shared/lib/formatadores';
import { usarServidorDeTeste } from '@/shared/testes/servidor';

import { PEDIDOS, renderizarPedidos, servirApi } from './cenarioDeTeste';

usarServidorDeTeste();

const [PRIMEIRO, SEGUNDO, TERCEIRO] = PEDIDOS as [
  (typeof PEDIDOS)[0],
  (typeof PEDIDOS)[0],
  (typeof PEDIDOS)[0],
];

describe('detalhe do pedido', () => {
  it('aberto pelo endereço, mostra os dados e o histórico com data e hora de cada transição', async () => {
    servirApi();
    renderizarPedidos(`/pedidos/${SEGUNDO.id}`);

    const painel = await screen.findByRole('dialog', { name: 'Pedido #1C0FFE Finalizado' });
    expect(within(painel).getByText('João Lima')).toBeInTheDocument();
    expect(within(painel).getByText('Mouse sem fio')).toBeInTheDocument();
    expect(within(painel).getByText('R$ 1.234,56')).toBeInTheDocument();
    const passos = within(within(painel).getByRole('list')).getAllByRole('listitem');
    expect(passos.map((passo) => passo.textContent)).toEqual([
      `Pendente${formatarDataComSegundos(new Date('2026-12-10T13:00:00.000Z'))}`,
      `Processando${formatarDataComSegundos(new Date('2026-12-10T13:00:01.000Z'))}`,
      `Finalizado${formatarDataComSegundos(new Date('2026-12-10T13:00:06.000Z'))}`,
    ]);
  });

  it('Esc fecha o painel, mantém os filtros e devolve o foco à linha', async () => {
    servirApi();
    const { router } = renderizarPedidos('/pedidos?status=Pendente');
    await userEvent.click(await screen.findByRole('link', { name: '#1C0FFE' }));
    expect(await screen.findByRole('dialog')).toHaveFocus();

    await userEvent.keyboard('{Escape}');

    await waitFor(() => expect(router.state.location.pathname).toBe('/pedidos'));
    expect(router.state.location.search).toBe('?status=Pendente');
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    await waitFor(() => expect(screen.getByRole('link', { name: '#1C0FFE' })).toHaveFocus());
  });

  it('aberto por link direto, fechar volta para a lista', async () => {
    servirApi();
    const { router } = renderizarPedidos(`/pedidos/${PRIMEIRO.id}`);
    await screen.findByRole('dialog', { name: /Pedido #1A6B90/ });

    await userEvent.click(screen.getByRole('button', { name: 'Fechar' }));

    expect(router.state.location.pathname).toBe('/pedidos');
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('as setas trocam para o pedido anterior e o seguinte da página', async () => {
    servirApi();
    const { router } = renderizarPedidos(`/pedidos/${SEGUNDO.id}`);
    await screen.findByRole('dialog', { name: /Pedido #1C0FFE/ });
    await screen.findByRole('link', { name: '#1A6B90' });

    await userEvent.keyboard('{ArrowDown}');
    expect(router.state.location.pathname).toBe(`/pedidos/${TERCEIRO.id}`);
    expect(await screen.findByRole('dialog', { name: /Pedido #1ABCDE/ })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Ir para o próximo pedido' })).toBeDisabled();

    await userEvent.keyboard('{ArrowUp}{ArrowUp}');
    expect(router.state.location.pathname).toBe(`/pedidos/${PRIMEIRO.id}`);
    expect(screen.getByRole('button', { name: 'Ir para o pedido anterior' })).toBeDisabled();
  });

  it('pedido inexistente ou de outra conta mostra o texto da API, sem tentar de novo', async () => {
    servirApi();
    renderizarPedidos('/pedidos/0193f6a2-0000-7000-8000-000000000999');

    const painel = await screen.findByRole('dialog', { name: 'Pedido #000999' });
    expect(await within(painel).findByRole('alert')).toHaveTextContent('Pedido não encontrado.');
    expect(
      within(painel).queryByRole('button', { name: 'Tentar novamente' }),
    ).not.toBeInTheDocument();
  });
});
