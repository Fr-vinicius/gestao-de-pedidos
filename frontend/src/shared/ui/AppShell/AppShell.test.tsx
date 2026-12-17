import { act, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ClipboardList, Package, Users } from 'lucide-react';
import { createMemoryRouter, Outlet, RouterProvider } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { CHAVE_DO_MENU } from '@/shared/lib/menu';
import { aplicarTema, CHAVE_DO_TEMA } from '@/shared/lib/tema';
import { simularLarguraDaTela } from '@/shared/testes/tela';

import {
  type AcaoDeSair,
  AppShell,
  type IdentidadeDaMoldura,
  type ItemDeNavegacao,
} from './AppShell';

const NAVEGACAO: ItemDeNavegacao[] = [
  { para: '/pedidos', rotulo: 'Pedidos', icone: ClipboardList },
  { para: '/clientes', rotulo: 'Clientes', icone: Users },
];

const PRONTA: IdentidadeDaMoldura = {
  estado: 'pronta',
  usuario: 'Maria Souza',
  email: 'maria@exemplo.com',
};

interface Opcoes {
  caminho?: string;
  identidade?: IdentidadeDaMoldura;
  sair?: AcaoDeSair;
}

function renderizar({
  caminho = '/pedidos',
  identidade = PRONTA,
  sair = { aoSair: vi.fn(), saindo: false },
}: Opcoes = {}) {
  const router = createMemoryRouter(
    [
      {
        element: (
          <AppShell
            marca={{ nome: 'Gestão de Pedidos', icone: Package }}
            navegacao={NAVEGACAO}
            identidade={identidade}
            sair={sair}
          >
            <Outlet />
          </AppShell>
        ),
        children: [
          { path: '/pedidos', element: <h1>Tela de pedidos</h1> },
          { path: '/clientes', element: <h1>Tela de clientes</h1> },
        ],
      },
    ],
    { initialEntries: [caminho] },
  );
  const tela = render(<RouterProvider router={router} />);
  return { sair, tela };
}

function menuLateral() {
  return screen.getByRole('complementary');
}

afterEach(() => {
  localStorage.clear();
  delete document.documentElement.dataset.theme;
});

describe('AppShell', () => {
  it('no desktop tem o menu escuro e o conteúdo, sem barra no topo com o nome da tela', () => {
    renderizar();

    const menu = screen.getByRole('navigation', { name: 'Menu principal' });
    expect(within(menu).getAllByRole('link')).toHaveLength(2);
    expect(within(menuLateral()).getByText('Gestão de Pedidos')).toBeInTheDocument();
    expect(within(screen.getByRole('main')).getByText('Tela de pedidos')).toBeInTheDocument();
    expect(screen.queryByRole('banner')).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Conta' })).not.toBeInTheDocument();
    expect(menuLateral()).toHaveAttribute('data-theme', 'dark');
  });

  it('marca o item atual com aria-current e navega pelo teclado', async () => {
    const usuario = userEvent.setup();
    renderizar({ caminho: '/clientes' });

    expect(screen.getByRole('link', { name: 'Clientes' })).toHaveAttribute('aria-current', 'page');
    expect(screen.getByRole('link', { name: 'Pedidos' })).not.toHaveAttribute('aria-current');

    screen.getByRole('link', { name: 'Pedidos' }).focus();
    await usuario.keyboard('{Enter}');

    expect(screen.getByText('Tela de pedidos')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Pedidos' })).toHaveAttribute('aria-current', 'page');
  });

  it('mostra só o cartão do usuário com os dados recebidos, sem bloco da conta no alto', () => {
    renderizar();

    const menu = within(menuLateral());
    expect(menu.getAllByText('Maria Souza')).toHaveLength(1);
    expect(menu.getByText('M')).toBeInTheDocument();
    expect(menu.getByText('maria@exemplo.com')).toHaveAttribute('title', 'maria@exemplo.com');
    expect(menuLateral().firstElementChild?.nextElementSibling).toBe(
      screen.getByRole('navigation', { name: 'Menu principal' }),
    );
  });

  it('enquanto o usuário carrega, anuncia o carregamento', () => {
    renderizar({ identidade: { estado: 'carregando' } });
    expect(within(menuLateral()).getByText('Carregando usuário…')).toBeInTheDocument();
    expect(screen.queryByText('maria@exemplo.com')).not.toBeInTheDocument();
  });

  it('com o usuário indisponível, avisa no lugar do cartão', () => {
    renderizar({ identidade: { estado: 'indisponivel' } });

    expect(within(menuLateral()).getByText('Dados do usuário indisponíveis.')).toBeInTheDocument();
  });

  it('no desktop o menu começa aberto, recolhe só com os ícones e expande de novo', async () => {
    const usuario = userEvent.setup();
    renderizar();

    const recolher = screen.getByRole('button', { name: 'Recolher menu' });
    expect(recolher).toHaveAttribute('aria-expanded', 'true');
    expect(screen.getByRole('link', { name: 'Pedidos' })).not.toHaveAttribute('title');
    expect(screen.getByRole('radiogroup', { name: 'Tema' })).toBeInTheDocument();

    await usuario.click(recolher);

    const expandir = screen.getByRole('button', { name: 'Expandir menu' });
    expect(expandir).toBe(recolher);
    expect(expandir).toHaveAttribute('aria-expanded', 'false');
    expect(expandir).toHaveFocus();
    expect(screen.getByRole('link', { name: 'Pedidos' })).toHaveAttribute('title', 'Pedidos');
    expect(within(menuLateral()).getByTitle('Maria Souza')).toBeInTheDocument();
    expect(screen.queryByRole('radiogroup')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: /^Usar tema/ })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Sair' })).toHaveAttribute('title', 'Sair');

    await usuario.keyboard('{Enter}');

    expect(screen.getByRole('button', { name: 'Recolher menu' })).toHaveAttribute(
      'aria-expanded',
      'true',
    );
    expect(screen.getByRole('radiogroup', { name: 'Tema' })).toBeInTheDocument();
  });

  it('a escolha de recolher fica guardada e vale na próxima abertura, acima da largura', async () => {
    const usuario = userEvent.setup();
    const { tela } = renderizar();

    await usuario.click(screen.getByRole('button', { name: 'Recolher menu' }));
    expect(localStorage.getItem(CHAVE_DO_MENU)).toBe('sim');

    tela.unmount();
    renderizar();
    expect(screen.getByRole('button', { name: 'Expandir menu' })).toHaveAttribute(
      'aria-expanded',
      'false',
    );

    await usuario.click(screen.getByRole('button', { name: 'Expandir menu' }));
    expect(localStorage.getItem(CHAVE_DO_MENU)).toBe('nao');
  });

  it('no tablet, com a escolha de manter aberto guardada, o menu abre', () => {
    localStorage.setItem(CHAVE_DO_MENU, 'nao');
    simularLarguraDaTela(768);
    renderizar();

    expect(screen.getByRole('button', { name: 'Recolher menu' })).toHaveAttribute(
      'aria-expanded',
      'true',
    );
  });

  it('no tablet o menu começa recolhido', () => {
    simularLarguraDaTela(768);
    renderizar();

    expect(screen.getByRole('button', { name: 'Expandir menu' })).toHaveAttribute(
      'aria-expanded',
      'false',
    );
  });

  it('a chave de tema troca o tema pelo clique e pelas setas, e o Tab segue para o Sair', async () => {
    aplicarTema('light');
    const usuario = userEvent.setup();
    renderizar();

    expect(screen.getByRole('radio', { name: 'Claro' })).toBeChecked();
    await usuario.click(screen.getByRole('radio', { name: 'Escuro' }));

    expect(document.documentElement).toHaveAttribute('data-theme', 'dark');
    expect(localStorage.getItem(CHAVE_DO_TEMA)).toBe('dark');
    expect(screen.getByRole('radio', { name: 'Escuro' })).toBeChecked();

    await usuario.keyboard('{ArrowLeft}');

    expect(document.documentElement).toHaveAttribute('data-theme', 'light');
    expect(screen.getByRole('radio', { name: 'Claro' })).toHaveFocus();

    await usuario.tab();
    expect(screen.getByRole('button', { name: 'Sair' })).toHaveFocus();
  });

  it('o botão Sair chama a ação', async () => {
    const { sair } = renderizar();

    await userEvent.click(screen.getByRole('button', { name: 'Sair' }));
    expect(sair.aoSair).toHaveBeenCalledOnce();
  });

  it('enquanto sai, o botão fica desativado com o gerúndio', () => {
    renderizar({ sair: { aoSair: vi.fn(), saindo: true } });

    expect(screen.getByRole('button', { name: 'Saindo…' })).toBeDisabled();
  });

  describe('no celular', () => {
    function abrirConta() {
      simularLarguraDaTela(390);
      const usuario = userEvent.setup();
      const resultado = renderizar();
      return { usuario, ...resultado };
    }

    it('a barra do alto tem a marca e o botão Conta, sem o nome da tela nem ação de página', () => {
      abrirConta();

      const barra = screen.getByRole('banner');
      expect(barra).toHaveAttribute('data-theme', 'dark');
      expect(barra).toHaveTextContent(/^Gestão de Pedidos/);
      expect(barra).not.toHaveTextContent('Tela de pedidos');
      expect(within(barra).getAllByRole('button')).toEqual([
        screen.getByRole('button', { name: 'Conta' }),
      ]);
    });

    it('o botão Conta abre o painel com o usuário, o tema e o sair', async () => {
      const { usuario } = abrirConta();
      const conta = screen.getByRole('button', { name: 'Conta' });
      expect(conta).toHaveAttribute('aria-expanded', 'false');
      expect(conta).toHaveTextContent('M');

      await usuario.click(conta);

      const painel = screen.getByRole('dialog', { name: 'Conta' });
      expect(painel).toHaveAttribute('aria-modal', 'true');
      expect(conta).toHaveAttribute('aria-expanded', 'true');
      expect(conta).toHaveAttribute('aria-controls', painel.id);
      expect(within(painel).getByText('maria@exemplo.com')).toBeInTheDocument();
      expect(within(painel).getByRole('radiogroup', { name: 'Tema' })).toBeInTheDocument();
      expect(within(painel).getByRole('button', { name: 'Sair' })).toBeInTheDocument();
      expect(within(painel).getByRole('button', { name: 'Fechar' })).toHaveFocus();
    });

    it('prende o foco dentro do painel', async () => {
      const { usuario } = abrirConta();
      await usuario.click(screen.getByRole('button', { name: 'Conta' }));
      const painel = within(screen.getByRole('dialog'));

      await usuario.tab();
      expect(painel.getByRole('radio', { checked: true })).toHaveFocus();
      await usuario.tab();
      expect(painel.getByRole('button', { name: 'Sair' })).toHaveFocus();
      await usuario.tab();
      expect(painel.getByRole('button', { name: 'Fechar' })).toHaveFocus();
      await usuario.tab({ shift: true });
      expect(painel.getByRole('button', { name: 'Sair' })).toHaveFocus();
    });

    it('Esc fecha o painel e devolve o foco ao botão Conta', async () => {
      const { usuario } = abrirConta();
      await usuario.click(screen.getByRole('button', { name: 'Conta' }));

      await usuario.keyboard('{Escape}');

      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
      expect(screen.getByRole('button', { name: 'Conta' })).toHaveFocus();
      expect(screen.getByRole('button', { name: 'Conta' })).toHaveAttribute(
        'aria-expanded',
        'false',
      );
    });

    it('o clique fora fecha o painel; o clique dentro não', async () => {
      const { usuario } = abrirConta();
      await usuario.click(screen.getByRole('button', { name: 'Conta' }));
      const painel = screen.getByRole('dialog');

      await usuario.click(within(painel).getByText('maria@exemplo.com'));
      expect(screen.getByRole('dialog')).toBeInTheDocument();

      await usuario.click(painel.parentElement!);
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    });

    it('Sair no painel fecha o painel e chama a ação', async () => {
      const { usuario, sair } = abrirConta();
      await usuario.click(screen.getByRole('button', { name: 'Conta' }));

      await usuario.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Sair' }));

      expect(sair.aoSair).toHaveBeenCalledOnce();
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    });

    it('a navegação continua na barra com os nomes, sem title', () => {
      abrirConta();

      expect(screen.getByRole('link', { name: 'Pedidos' })).not.toHaveAttribute('title');
    });

    it('se a janela alargar com o painel aberto, o painel some', async () => {
      const { usuario } = abrirConta();
      await usuario.click(screen.getByRole('button', { name: 'Conta' }));

      act(() => simularLarguraDaTela(1440));

      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
      expect(screen.queryByRole('button', { name: 'Conta' })).not.toBeInTheDocument();
      expect(screen.getByRole('button', { name: 'Recolher menu' })).toBeInTheDocument();
    });
  });
});
