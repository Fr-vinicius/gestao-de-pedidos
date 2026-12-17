import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { delay, http as rede, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';

import { formatarData } from '@/shared/lib/formatadores';
import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { cabecalhosDaPagina, PEDIDOS, renderizarPedidos, servirApi } from './cenarioDeTeste';

usarServidorDeTeste();

const linhas = () => screen.getAllByRole('row').slice(1);

describe('lista de pedidos', () => {
  it('mostra os pedidos na tabela com número curto, valor em reais e o status escrito', async () => {
    servirApi();
    renderizarPedidos('/pedidos');

    expect(await screen.findByRole('link', { name: '#1A6B90' })).toBeInTheDocument();
    const [primeira, segunda] = linhas();
    expect(within(primeira as HTMLElement).getByText('Maria Souza')).toBeInTheDocument();
    expect(within(primeira as HTMLElement).getByText('Pendente')).toBeInTheDocument();
    expect(within(segunda as HTMLElement).getByText('R$ 1.234,56')).toBeInTheDocument();
    // Pedido de outro dia: a data inteira, no fuso de quem roda o teste.
    expect(
      within(segunda as HTMLElement).getByText(formatarData(new Date('2026-12-10T13:00:00.000Z'))),
    ).toBeInTheDocument();
    expect(screen.getByText('3 pedidos')).toBeInTheDocument();
  });

  it('primeira carga mostra o esqueleto no formato da tabela', async () => {
    servirApi();
    servidor.use(
      rede.get('/api/orders', async () => {
        await delay('infinite');
        return HttpResponse.json([]);
      }),
    );
    renderizarPedidos('/pedidos');

    expect(await screen.findByText('Carregando pedidos…')).toBeInTheDocument();
    expect(screen.getByRole('table')).toBeInTheDocument();
    expect(linhas()).toHaveLength(5);
  });

  it('sem pedido nenhum, mostra o vazio com a ação de criar', async () => {
    servirApi({ pedidos: [], resumo: { pendente: 0, processando: 0, finalizado: 0 } });
    renderizarPedidos('/pedidos');

    expect(await screen.findByText('Nenhum pedido ainda.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Criar pedido' })).toBeInTheDocument();
  });

  it('busca sem resultado mostra o termo e limpa os filtros', async () => {
    servirApi({ pedidos: [] });
    const { router } = renderizarPedidos('/pedidos?busca=maria');

    expect(await screen.findByText('Nenhum pedido encontrado para "maria".')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Limpar filtros' }));

    expect(router.state.location.search).toBe('');
  });

  it('erro na lista aparece só no bloco da lista, com tentar novamente', async () => {
    servirApi();
    servidor.use(rede.get('/api/orders', () => HttpResponse.error(), { once: true }));
    renderizarPedidos('/pedidos');

    expect(await screen.findByText(/Não foi possível carregar os pedidos\./)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Total/ })).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Tentar novamente' }));

    expect(await screen.findByRole('link', { name: '#1A6B90' })).toBeInTheDocument();
  });

  it('os cards mostram a contagem e filtram a lista pela URL', async () => {
    const { pedidas } = servirApi({
      resumo: { pendente: 1204, processando: 3, finalizado: 9 },
    });
    const { router } = renderizarPedidos('/pedidos');

    const pendentes = await screen.findByRole('button', { name: 'Pendentes 1.204' });
    expect(screen.getByRole('button', { name: 'Total 1.216' })).toHaveAttribute(
      'aria-pressed',
      'true',
    );
    await userEvent.click(pendentes);

    expect(router.state.location.search).toBe('?status=Pendente');
    expect(pendentes).toHaveAttribute('aria-pressed', 'true');
    await waitFor(() => expect(pedidas.at(-1)?.searchParams.get('status')).toBe('Pendente'));
    expect(screen.getByRole('radio', { name: 'Pendente' })).toBeChecked();

    await userEvent.click(pendentes);
    expect(router.state.location.search).toBe('');
  });

  it('os chips de status filtram pela URL, e Todos tira o filtro', async () => {
    const { pedidas } = servirApi();
    const { router } = renderizarPedidos('/pedidos?pagina=2');
    const status = await screen.findByRole('radiogroup', { name: 'Status' });
    expect(within(status).getByRole('radio', { name: 'Todos' })).toBeChecked();

    await userEvent.click(within(status).getByRole('radio', { name: 'Processando' }));

    expect(router.state.location.search).toBe('?status=Processando');
    await waitFor(() => expect(pedidas.at(-1)?.searchParams.get('status')).toBe('Processando'));
    expect(screen.getByRole('button', { name: /^Processando/ })).toHaveAttribute(
      'aria-pressed',
      'true',
    );

    await userEvent.click(within(status).getByRole('radio', { name: 'Todos' }));
    expect(router.state.location.search).toBe('');
  });

  it('a busca vai para a URL depois da pausa e volta para a primeira página', async () => {
    const { pedidas } = servirApi();
    const { router } = renderizarPedidos('/pedidos?pagina=2');
    await screen.findByRole('link', { name: '#1A6B90' });

    await userEvent.type(screen.getByRole('searchbox'), 'mar');

    await waitFor(() => expect(router.state.location.search).toBe('?busca=mar'));
    await waitFor(() => expect(pedidas.at(-1)?.searchParams.get('busca')).toBe('mar'));
  });

  it('a ordem pela coluna fica na URL e inverte no segundo clique', async () => {
    const { pedidas } = servirApi();
    const { router } = renderizarPedidos('/pedidos');
    await screen.findByRole('link', { name: '#1A6B90' });
    expect(pedidas[0]?.searchParams.get('ordem')).toBe('data_criacao:desc');

    await userEvent.click(screen.getByRole('button', { name: 'Valor' }));
    expect(router.state.location.search).toBe('?ordem=valor%3Adesc');
    expect(screen.getByRole('columnheader', { name: 'Valor' })).toHaveAttribute(
      'aria-sort',
      'descending',
    );
    await userEvent.click(screen.getByRole('button', { name: 'Valor' }));

    expect(router.state.location.search).toBe('?ordem=valor%3Aasc');
    await waitFor(() => expect(pedidas.at(-1)?.searchParams.get('ordem')).toBe('valor:asc'));
  });

  it('a paginação usa os totais dos headers e põe a página na URL', async () => {
    const { pedidas } = servirApi({ total: 45 });
    const { router } = renderizarPedidos('/pedidos');

    expect(await screen.findByText('1–20 de 45')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Ir para a próxima página' }));

    expect(router.state.location.search).toBe('?pagina=2');
    await waitFor(() => expect(pedidas.at(-1)?.searchParams.get('pagina')).toBe('2'));
    expect(await screen.findByText('Página 2 de 3')).toBeInTheDocument();
  });

  it('trocar de página mantém a lista anterior a 55% com "Atualizando…" até a nova chegar', async () => {
    servirApi({ total: 45 });
    renderizarPedidos('/pedidos');
    await screen.findByRole('link', { name: '#1A6B90' });
    servidor.use(
      rede.get('/api/orders', async () => {
        await delay('infinite');
        return HttpResponse.json(PEDIDOS, { headers: cabecalhosDaPagina(45, 2) });
      }),
    );

    await userEvent.click(screen.getByRole('button', { name: 'Ir para a próxima página' }));

    expect(await screen.findByText('Atualizando…')).toBeInTheDocument();
    expect(screen.getByRole('table')).toHaveAttribute('aria-busy', 'true');
    expect(screen.getByRole('link', { name: '#1A6B90' })).toBeInTheDocument();
  });

  it('clicar na linha abre o detalhe sem perder os filtros', async () => {
    servirApi();
    const { router } = renderizarPedidos('/pedidos?status=Pendente');
    await screen.findByRole('link', { name: '#1A6B90' });

    await userEvent.click(within(linhas()[1] as HTMLElement).getByText('João Lima'));

    expect(router.state.location.pathname).toBe('/pedidos/0193f6a2-7c1e-7b3a-9c51-2f4e8d1c0ffe');
    expect(router.state.location.search).toBe('?status=Pendente');
    expect(await screen.findByRole('dialog', { name: /Pedido #1C0FFE/ })).toBeInTheDocument();
    // Abrir pela lista marca a linha, sem o destaque de pedido recém-criado.
    expect(linhas()[1]).toHaveAttribute('data-selecionada', 'true');
    expect(linhas()[1]).not.toHaveAttribute('data-destacada');
  });
});
