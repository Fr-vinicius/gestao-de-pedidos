import { QueryClient } from '@tanstack/react-query';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { delay, http as rede, HttpResponse } from 'msw';
import { StrictMode } from 'react';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { describe, expect, it } from 'vitest';

import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { Provedores } from './Provedores';
import { rotas } from './rotas';

usarServidorDeTeste();

const SESSAO = { access_token: 'token-do-teste', expira_em: '2026-12-17T14:47:05.000Z' };
const EU = {
  usuario: { id: 'u1', nome: 'Maria Souza', email: 'maria@exemplo.com' },
  conta: { id: 'c1', nome: 'Loja da Maria' },
};
const SEM_SESSAO = HttpResponse.json(
  { title: 'Sessão expirada. Entrar novamente para continuar.', codigo: 'refresh_token.inativo' },
  { status: 401 },
);

function comSessaoNoCookie() {
  const contagem = { renovacoes: 0 };
  servidor.use(
    rede.post('/api/auth/refresh', () => {
      contagem.renovacoes += 1;
      return HttpResponse.json(SESSAO);
    }),
    rede.get('/api/auth/me', () => HttpResponse.json(EU)),
  );
  return contagem;
}

function semSessao() {
  servidor.use(rede.post('/api/auth/refresh', () => SEM_SESSAO.clone()));
}

function renderizarApp(caminho: string) {
  const router = createMemoryRouter(rotas, { initialEntries: [caminho] });
  const clienteDeConsultas = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  // Com StrictMode, como no main.tsx: os efeitos rodam duas vezes ao montar.
  render(
    <StrictMode>
      <Provedores clienteDeConsultas={clienteDeConsultas}>
        <RouterProvider router={router} />
      </Provedores>
    </StrictMode>,
  );
  return { router, clienteDeConsultas };
}

describe('rotas do app', () => {
  it('ao abrir (ou depois de um F5), restaura a sessão pelo cookie antes de decidir, sem mostrar o login', async () => {
    servidor.use(
      rede.post('/api/auth/refresh', async () => {
        await delay(50);
        return HttpResponse.json(SESSAO);
      }),
      rede.get('/api/auth/me', () => HttpResponse.json(EU)),
    );
    const { router } = renderizarApp('/clientes');

    expect(screen.getByRole('status')).toHaveTextContent('Carregando sessão…');
    expect(screen.getByRole('navigation', { name: 'Menu principal' })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Entrar' })).not.toBeInTheDocument();

    expect(await screen.findByRole('heading', { level: 1, name: 'Clientes' })).toBeInTheDocument();
    expect(await screen.findByText('Loja da Maria')).toBeInTheDocument();
    // O nome de quem entrou aparece no bloco da conta e no cartão do usuário.
    expect(screen.getAllByText('Maria Souza')).toHaveLength(2);
    expect(screen.getByText('maria@exemplo.com')).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/clientes');
  });

  it('o StrictMode e a restauração juntos fazem uma renovação só', async () => {
    const contagem = comSessaoNoCookie();
    renderizarApp('/pedidos');

    await screen.findByText('Loja da Maria');
    expect(contagem.renovacoes).toBe(1);
  });

  it('sem sessão, rota protegida leva ao login guardando a rota pedida', async () => {
    semSessao();
    const { router } = renderizarApp('/produtos?busca=curso');

    expect(await screen.findByRole('heading', { name: 'Entrar' })).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/entrar');
    expect(router.state.location.state).toEqual({ de: '/produtos?busca=curso' });
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('quem já tem sessão e abre o login vai para o app', async () => {
    comSessaoNoCookie();
    const { router } = renderizarApp('/entrar');

    expect(await screen.findByRole('heading', { level: 1, name: 'Pedidos' })).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/pedidos');
  });

  it('a raiz abre a lista de pedidos', async () => {
    comSessaoNoCookie();
    const { router } = renderizarApp('/');

    expect(await screen.findByRole('heading', { level: 1, name: 'Pedidos' })).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/pedidos');
  });

  it('navega pelo menu, com o item atual marcado, o caminho na topbar e o cabeçalho de cada página', async () => {
    comSessaoNoCookie();
    const usuario = userEvent.setup();
    renderizarApp('/pedidos');
    await screen.findByRole('heading', { level: 1, name: 'Pedidos' });
    const menu = screen.getByRole('navigation', { name: 'Menu principal' });

    for (const pagina of ['Clientes', 'Produtos', 'Perguntas', 'Pedidos']) {
      await usuario.click(within(menu).getByRole('link', { name: pagina }));
      expect(await screen.findByRole('heading', { level: 1, name: pagina })).toBeInTheDocument();
      // O <header> do cabeçalho da página também conta como banner no jsdom; a topbar é a do botão Conta.
      const topbar = screen.getByRole('button', { name: 'Conta' }).closest('header');
      expect(topbar).toHaveTextContent(pagina);
      expect(within(menu).getByRole('link', { name: pagina })).toHaveAttribute(
        'aria-current',
        'page',
      );
    }
  });

  it('sair encerra a sessão no servidor, limpa o cache e volta ao login', async () => {
    comSessaoNoCookie();
    let autorizacaoDoLogout: string | null = null;
    servidor.use(
      rede.post('/api/auth/logout', ({ request }) => {
        autorizacaoDoLogout = request.headers.get('Authorization');
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const usuario = userEvent.setup();
    const { router, clienteDeConsultas } = renderizarApp('/clientes');
    await screen.findByText('Loja da Maria');

    await usuario.click(screen.getByRole('button', { name: 'Sair' }));

    expect(await screen.findByRole('heading', { name: 'Entrar' })).toBeInTheDocument();
    expect(autorizacaoDoLogout).toBe('Bearer token-do-teste');
    expect(router.state.location.state).toBeNull();
    expect(clienteDeConsultas.getQueryCache().getAll()).toHaveLength(0);
    expect(screen.queryByText(/Sessão expirada/)).not.toBeInTheDocument();
  });

  it('falha ao sair mantém a sessão e mostra o erro', async () => {
    comSessaoNoCookie();
    servidor.use(rede.post('/api/auth/logout', () => HttpResponse.error()));
    const usuario = userEvent.setup();
    renderizarApp('/pedidos');
    await screen.findByText('Loja da Maria');

    await usuario.click(screen.getByRole('button', { name: 'Sair' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Sem conexão com o servidor.');
    expect(screen.getByRole('heading', { level: 1, name: 'Pedidos' })).toBeInTheDocument();
  });

  it('sessão que expira no meio do uso volta ao login com o aviso e guarda a rota', async () => {
    servidor.use(
      rede.post('/api/auth/refresh', () => HttpResponse.json(SESSAO), { once: true }),
      rede.post('/api/auth/refresh', () => SEM_SESSAO.clone()),
      rede.get('/api/auth/me', () =>
        HttpResponse.json({ title: 'Sessão ausente ou expirada.' }, { status: 401 }),
      ),
    );
    const { router } = renderizarApp('/produtos');

    expect(await screen.findByRole('heading', { name: 'Entrar' })).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent(
      'Sessão expirada. Entrar novamente para continuar.',
    );
    expect(router.state.location.state).toEqual({ de: '/produtos' });
  });

  it('sem conexão ao abrir, mostra o erro e tenta de novo', async () => {
    comSessaoNoCookie();
    servidor.use(rede.post('/api/auth/refresh', () => HttpResponse.error(), { once: true }));
    const usuario = userEvent.setup();
    renderizarApp('/pedidos');

    expect(await screen.findByRole('alert')).toHaveTextContent('Sem conexão com o servidor.');
    await usuario.click(screen.getByRole('button', { name: 'Tentar novamente' }));

    expect(await screen.findByRole('heading', { level: 1, name: 'Pedidos' })).toBeInTheDocument();
  });

  it('rota inexistente mostra a página própria', async () => {
    semSessao();
    renderizarApp('/nao-existe');

    expect(screen.getByRole('heading', { name: 'Página não encontrada' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Ir para pedidos' })).toHaveAttribute(
      'href',
      '/pedidos',
    );
    await waitFor(() => expect(screen.queryByRole('status')).not.toBeInTheDocument());
  });
});
