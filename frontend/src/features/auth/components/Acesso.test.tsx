import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { delay, http as rede, HttpResponse } from 'msw';
import { createMemoryRouter, type InitialEntry, RouterProvider } from 'react-router';
import { beforeEach, describe, expect, it } from 'vitest';

import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { PaginaDeCadastro } from './PaginaDeCadastro';
import { PaginaDeEntrada } from './PaginaDeEntrada';
import { ProvedorDeSessao } from './ProvedorDeSessao';
import { RotaPublica } from './RotaPublica';

usarServidorDeTeste();

const SESSAO = { access_token: 'token-do-teste', expira_em: '2026-12-17T14:47:05.000Z' };
const CREDENCIAIS_INCORRETAS =
  'E-mail ou senha incorretos. Após 5 tentativas erradas, o acesso fica bloqueado por 15 minutos.';

beforeEach(() => {
  // A tela abre sem sessão: a renovação pelo cookie é recusada.
  servidor.use(
    rede.post('/api/auth/refresh', () =>
      HttpResponse.json(
        {
          title: 'Sessão expirada. Entrar novamente para continuar.',
          codigo: 'refresh_token.inativo',
        },
        { status: 401 },
      ),
    ),
  );
});

function renderizar(entrada: InitialEntry) {
  const router = createMemoryRouter(
    [
      {
        element: <RotaPublica inicio="/pedidos" />,
        children: [
          { path: '/entrar', element: <PaginaDeEntrada cadastro="/cadastro" /> },
          { path: '/cadastro', element: <PaginaDeCadastro entrada="/entrar" /> },
        ],
      },
      { path: '/pedidos', element: <p>Lista de pedidos</p> },
      { path: '/clientes', element: <p>Lista de clientes</p> },
    ],
    { initialEntries: [entrada] },
  );
  const clienteDeConsultas = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(
    <QueryClientProvider client={clienteDeConsultas}>
      <ProvedorDeSessao>
        <RouterProvider router={router} />
      </ProvedorDeSessao>
    </QueryClientProvider>,
  );
  return router;
}

async function abrirLogin(entrada: InitialEntry = '/entrar') {
  const router = renderizar(entrada);
  await screen.findByRole('heading', { name: 'Entrar' });
  return router;
}

describe('login', () => {
  it('abre no card do design system: marca, título, campos sem asterisco e o link para o cadastro', async () => {
    await abrirLogin();

    expect(screen.getByText('Gestão de Pedidos')).toBeInTheDocument();
    const cartao = screen.getByRole('region', { name: 'Entrar' });
    expect(within(cartao).getByRole('heading', { level: 1, name: 'Entrar' })).toBeInTheDocument();
    // O obrigatório vai só no aria-required: sem asterisco e sem legenda de obrigatório.
    expect(within(cartao).getByLabelText('E-mail')).toHaveAttribute('aria-required', 'true');
    expect(within(cartao).getByLabelText('Senha')).toHaveAttribute('aria-required', 'true');
    expect(cartao).not.toHaveTextContent('*');
    expect(cartao).not.toHaveTextContent(/obrigatório/i);
    expect(within(cartao).getByRole('button', { name: 'Entrar' })).toHaveAttribute(
      'type',
      'submit',
    );
    expect(screen.getByRole('link', { name: 'Criar uma conta nova' })).toBeInTheDocument();
  });

  it('valida no cliente com as mensagens do backend, sem chamar a API', async () => {
    const usuario = userEvent.setup();
    await abrirLogin();

    await usuario.click(screen.getByRole('button', { name: 'Entrar' }));

    expect(screen.getByLabelText('E-mail')).toHaveAccessibleDescription('Campo obrigatório.');
    expect(screen.getByLabelText('Senha')).toHaveAccessibleDescription('Campo obrigatório.');
    expect(screen.getByLabelText('E-mail')).toHaveFocus();
  });

  it('mostra o erro do campo depois de sair dele', async () => {
    const usuario = userEvent.setup();
    await abrirLogin();

    await usuario.type(screen.getByLabelText('E-mail'), 'maria');
    expect(screen.queryByText(/E-mail inválido/)).not.toBeInTheDocument();
    await usuario.tab();

    expect(
      screen.getByText('E-mail inválido. Use o formato nome@dominio.com.'),
    ).toBeInTheDocument();
  });

  it('desativa o botão e mostra o gerúndio durante o envio, e depois vai para a lista de pedidos', async () => {
    servidor.use(
      rede.post('/api/auth/login', async () => {
        await delay(50);
        return HttpResponse.json(SESSAO);
      }),
    );
    const usuario = userEvent.setup();
    await abrirLogin();

    await usuario.type(screen.getByLabelText('E-mail'), 'maria@exemplo.com');
    await usuario.type(screen.getByLabelText('Senha'), 'senha-segura');
    await usuario.click(screen.getByRole('button', { name: 'Entrar' }));

    const enviando = await screen.findByRole('button', { name: 'Entrando…' });
    expect(enviando).toBeDisabled();
    expect(await screen.findByText('Lista de pedidos')).toBeInTheDocument();
  });

  it('depois de entrar, volta para a rota que a pessoa tentou abrir', async () => {
    servidor.use(rede.post('/api/auth/login', () => HttpResponse.json(SESSAO)));
    const usuario = userEvent.setup();
    await abrirLogin({ pathname: '/entrar', state: { de: '/clientes' } });

    await usuario.type(screen.getByLabelText('E-mail'), 'maria@exemplo.com');
    await usuario.type(screen.getByLabelText('Senha'), 'senha-segura');
    await usuario.click(screen.getByRole('button', { name: 'Entrar' }));

    expect(await screen.findByText('Lista de clientes')).toBeInTheDocument();
  });

  it('credenciais recusadas aparecem no alerta do topo, com o texto do backend', async () => {
    servidor.use(
      rede.post('/api/auth/login', () =>
        HttpResponse.json(
          { title: CREDENCIAIS_INCORRETAS, status: 401, codigo: 'usuario.credenciais_invalidas' },
          { status: 401 },
        ),
      ),
    );
    const usuario = userEvent.setup();
    await abrirLogin();

    await usuario.type(screen.getByLabelText('E-mail'), 'maria@exemplo.com');
    await usuario.type(screen.getByLabelText('Senha'), 'senha-errada');
    await usuario.click(screen.getByRole('button', { name: 'Entrar' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(CREDENCIAIS_INCORRETAS);
    expect(screen.getByLabelText('E-mail')).not.toHaveAttribute('aria-invalid');
    expect(screen.getByRole('button', { name: 'Entrar' })).toBeEnabled();
  });

  it('erro 400 da API cai em cada campo pelo nome', async () => {
    servidor.use(
      rede.post('/api/auth/login', () =>
        HttpResponse.json(
          {
            title: 'Dados inválidos.',
            status: 400,
            errors: { email: ['E-mail inválido. Use o formato nome@dominio.com.'] },
          },
          { status: 400 },
        ),
      ),
    );
    const usuario = userEvent.setup();
    await abrirLogin();

    await usuario.type(screen.getByLabelText('E-mail'), 'maria@exemplo.com');
    await usuario.type(screen.getByLabelText('Senha'), 'senha');
    await usuario.click(screen.getByRole('button', { name: 'Entrar' }));

    await waitFor(() =>
      expect(screen.getByLabelText('E-mail')).toHaveAccessibleDescription(
        'E-mail inválido. Use o formato nome@dominio.com.',
      ),
    );
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('limite de requisições mostra o texto do backend e quantos segundos esperar', async () => {
    servidor.use(
      rede.post('/api/auth/login', () =>
        HttpResponse.json(
          { title: 'Muitas requisições. Aguardar antes de tentar novamente.', status: 429 },
          { status: 429, headers: { 'Retry-After': '37' } },
        ),
      ),
    );
    const usuario = userEvent.setup();
    await abrirLogin();

    await usuario.type(screen.getByLabelText('E-mail'), 'maria@exemplo.com');
    await usuario.type(screen.getByLabelText('Senha'), 'senha');
    await usuario.click(screen.getByRole('button', { name: 'Entrar' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Muitas requisições. Aguardar antes de tentar novamente. Tempo de espera: 37 segundos.',
    );
  });

  it('sem conexão, avisa no alerta', async () => {
    servidor.use(rede.post('/api/auth/login', () => HttpResponse.error()));
    const usuario = userEvent.setup();
    await abrirLogin();

    await usuario.type(screen.getByLabelText('E-mail'), 'maria@exemplo.com');
    await usuario.type(screen.getByLabelText('Senha'), 'senha');
    await usuario.click(screen.getByRole('button', { name: 'Entrar' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Sem conexão com o servidor. Conferir a conexão e tentar novamente.',
    );
  });

  it('leva ao cadastro mantendo a rota que a pessoa tentou abrir', async () => {
    const usuario = userEvent.setup();
    const router = await abrirLogin({ pathname: '/entrar', state: { de: '/clientes' } });

    await usuario.click(screen.getByRole('link', { name: 'Criar uma conta nova' }));

    expect(await screen.findByRole('heading', { name: 'Criar conta' })).toBeInTheDocument();
    expect(router.state.location.state).toEqual({ de: '/clientes' });
  });
});

describe('cadastro de conta', () => {
  async function abrirCadastro() {
    renderizar('/cadastro');
    await screen.findByRole('heading', { name: 'Criar conta' });
  }

  async function preencher(usuario: ReturnType<typeof userEvent.setup>) {
    await usuario.type(screen.getByLabelText('Nome da conta'), 'Loja da Maria');
    await usuario.type(screen.getByLabelText('Nome'), 'Maria Souza');
    await usuario.type(screen.getByLabelText('E-mail'), 'maria@exemplo.com');
    await usuario.type(screen.getByLabelText('Senha'), 'senha-segura');
  }

  it('abre no mesmo card, com os quatro campos sem asterisco', async () => {
    await abrirCadastro();

    const cartao = screen.getByRole('region', { name: 'Criar conta' });
    for (const rotulo of ['Nome da conta', 'Nome', 'E-mail', 'Senha']) {
      expect(within(cartao).getByLabelText(rotulo)).toHaveAttribute('aria-required', 'true');
    }
    expect(cartao).not.toHaveTextContent('*');
    expect(
      screen.getByRole('link', { name: 'Entrar com uma conta existente' }),
    ).toBeInTheDocument();
  });

  it('valida no cliente com as mensagens do backend', async () => {
    const usuario = userEvent.setup();
    await abrirCadastro();

    await usuario.type(screen.getByLabelText('E-mail'), 'maria@');
    await usuario.type(screen.getByLabelText('Senha'), '1234567');
    await usuario.click(screen.getByRole('button', { name: 'Criar conta' }));

    expect(screen.getByLabelText('Nome da conta')).toHaveAccessibleDescription(
      'Nome da empresa ou da loja. Campo obrigatório.',
    );
    expect(screen.getByLabelText('Nome')).toHaveAccessibleDescription('Campo obrigatório.');
    expect(screen.getByLabelText('E-mail')).toHaveAccessibleDescription(
      'E-mail inválido. Use o formato nome@dominio.com.',
    );
    expect(screen.getByLabelText('Senha')).toHaveAccessibleDescription(
      'De 8 a 128 caracteres. Senha deve ter de 8 a 128 caracteres.',
    );
  });

  it('envia, mostra o gerúndio e entra no app', async () => {
    let corpo: unknown = null;
    servidor.use(
      rede.post('/api/auth/register', async ({ request }) => {
        corpo = await request.json();
        await delay(50);
        return HttpResponse.json(SESSAO, { status: 201 });
      }),
    );
    const usuario = userEvent.setup();
    await abrirCadastro();

    await preencher(usuario);
    await usuario.click(screen.getByRole('button', { name: 'Criar conta' }));

    expect(await screen.findByRole('button', { name: 'Criando conta…' })).toBeDisabled();
    expect(await screen.findByText('Lista de pedidos')).toBeInTheDocument();
    expect(corpo).toEqual({
      nome_da_conta: 'Loja da Maria',
      nome: 'Maria Souza',
      email: 'maria@exemplo.com',
      senha: 'senha-segura',
    });
  });

  it('erro 400 da API cai no campo pelo nome do JSON', async () => {
    servidor.use(
      rede.post('/api/auth/register', () =>
        HttpResponse.json(
          {
            title: 'Dados inválidos.',
            status: 400,
            errors: { nome_da_conta: ['Use no máximo 120 caracteres.'] },
          },
          { status: 400 },
        ),
      ),
    );
    const usuario = userEvent.setup();
    await abrirCadastro();

    await preencher(usuario);
    await usuario.click(screen.getByRole('button', { name: 'Criar conta' }));

    await waitFor(() =>
      expect(screen.getByLabelText('Nome da conta')).toHaveAccessibleDescription(
        'Nome da empresa ou da loja. Use no máximo 120 caracteres.',
      ),
    );
    expect(screen.getByLabelText('Nome da conta')).toHaveFocus();
  });

  it('e-mail já cadastrado aparece no campo de e-mail', async () => {
    const titulo = 'E-mail já cadastrado. Entrar com este e-mail ou usar outro.';
    servidor.use(
      rede.post('/api/auth/register', () =>
        HttpResponse.json(
          { title: titulo, status: 409, codigo: 'usuario.email_ja_cadastrado' },
          { status: 409 },
        ),
      ),
    );
    const usuario = userEvent.setup();
    await abrirCadastro();

    await preencher(usuario);
    await usuario.click(screen.getByRole('button', { name: 'Criar conta' }));

    await waitFor(() =>
      expect(screen.getByLabelText('E-mail')).toHaveAccessibleDescription(titulo),
    );
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('erro sem campo vai para o alerta do topo', async () => {
    servidor.use(
      rede.post('/api/auth/register', () =>
        HttpResponse.json(
          { title: 'Erro inesperado. Tentar novamente em instantes.', status: 500 },
          { status: 500 },
        ),
      ),
    );
    const usuario = userEvent.setup();
    await abrirCadastro();

    await preencher(usuario);
    await usuario.click(screen.getByRole('button', { name: 'Criar conta' }));

    const alerta = await screen.findByRole('alert');
    expect(
      within(alerta).getByText('Erro inesperado. Tentar novamente em instantes.'),
    ).toBeVisible();
  });
});
