import { act, fireEvent, screen, waitFor, within } from '@testing-library/react';
import userEvent, { type UserEvent } from '@testing-library/user-event';
import { delay, http as rede, HttpResponse } from 'msw';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { mesmoNome } from '@/shared/model/escolhaDeCadastro';
import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { cabecalhosDaPagina, pedidoDaApi, renderizarPedidos, servirApi } from './cenarioDeTeste';

usarServidorDeTeste();

afterEach(() => {
  vi.useRealTimers();
});

interface ClienteDaApi {
  id: string;
  nome: string;
  email: string | null;
  criado_em: string;
}

const MARIA: ClienteDaApi = {
  id: '0193f6a3-0000-7000-8000-00000000000a',
  nome: 'Maria Souza',
  email: 'maria@exemplo.com',
  criado_em: '2026-12-10T13:00:00.000Z',
};
const OUTRA_MARIA: ClienteDaApi = {
  id: '0193f6a3-0000-7000-8000-00000000000b',
  nome: 'Maria Souza',
  email: null,
  criado_em: '2026-12-15T09:20:00.000Z',
};
const CURSO = {
  id: '0193f6a4-0000-7000-8000-00000000000c',
  nome: 'Curso de Excel',
  preco: 249.9,
  criado_em: '2026-12-10T13:00:00.000Z',
};
const CRIADO = pedidoDaApi({ id: '0193f6a2-7c1e-7b3a-9c51-2f4e8dabc123', status: 'Pendente' });

interface Cadastro {
  nome: string;
}

function filtrar<T extends Cadastro>(lista: T[], url: URL): T[] {
  const nome = url.searchParams.get('nome');
  const busca = (url.searchParams.get('busca') ?? '').toLowerCase();
  return lista.filter((item) =>
    nome ? mesmoNome(item.nome, nome) : item.nome.toLowerCase().includes(busca),
  );
}

/**
 * Clientes e produtos da conta, e o POST de pedido, que guarda o corpo e a chave de cada envio. As
 * buscas de clientes ficam em `buscasDeClientes`, para contar as idas à API.
 */
function servirCadastros({ clientes = [MARIA], produtos = [CURSO] } = {}) {
  const envios: { corpo: unknown; chave: string | null }[] = [];
  const buscasDeClientes: URL[] = [];
  servirApi({ pedidos: [CRIADO] });
  servidor.use(
    rede.get('/api/customers', ({ request }) => {
      buscasDeClientes.push(new URL(request.url));
      const lista = filtrar(clientes, new URL(request.url));
      return HttpResponse.json(lista, { headers: cabecalhosDaPagina(lista.length) });
    }),
    rede.get('/api/products', ({ request }) => {
      const lista = filtrar(produtos, new URL(request.url));
      return HttpResponse.json(lista, { headers: cabecalhosDaPagina(lista.length) });
    }),
    rede.post('/api/orders', async ({ request }) => {
      envios.push({ corpo: await request.json(), chave: request.headers.get('Idempotency-Key') });
      return HttpResponse.json(CRIADO, { status: 201 });
    }),
  );
  return Object.assign(envios, { buscasDeClientes });
}

const campoCliente = () => screen.getByRole('combobox', { name: 'Cliente' });
const campoProduto = () => screen.getByRole('combobox', { name: 'Produto' });
const botaoCriar = () => screen.getByRole('button', { name: /Criar pedido|Criando…/ });

async function escolher(usuario: UserEvent, campo: HTMLElement, texto: string, opcao: RegExp) {
  await usuario.clear(campo);
  await usuario.type(campo, texto);
  await usuario.click(await screen.findByRole('option', { name: opcao }));
}

async function preencherComCadastros(usuario: UserEvent) {
  await escolher(usuario, campoCliente(), 'Maria', /maria@exemplo\.com/);
  await escolher(usuario, campoProduto(), 'Curso', /Curso de Excel/);
}

/** Digitar sem escolher nada na lista, e sair do campo. */
async function digitar(usuario: UserEvent, campo: HTMLElement, texto: string) {
  await usuario.clear(campo);
  await usuario.type(campo, texto);
  await usuario.tab();
}

describe('novo pedido', () => {
  it('abre com as duas seções, sem legenda, o botão desativado e a contagem zerada', async () => {
    servirCadastros();
    renderizarPedidos('/pedidos/novo');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Novo pedido' }),
    ).toBeInTheDocument();
    const secoes = screen.getAllByRole('region');
    expect(secoes.map((secao) => within(secao).getByRole('heading').textContent)).toEqual([
      'Cliente',
      'Produto e valor',
    ]);
    // Só o título e os campos: nada de legenda entre eles.
    for (const secao of secoes) {
      expect(within(secao).getByRole('heading').nextElementSibling?.tagName).toBe('DIV');
    }
    expect(screen.getByText('0 de 2 seções completas')).toBeInTheDocument();
    expect(botaoCriar()).toBeDisabled();
  });

  it('cliente e produto escolhidos vão pelo id, e o valor vem do preço do produto', async () => {
    const envios = servirCadastros();
    const usuario = userEvent.setup();
    const { router } = renderizarPedidos('/pedidos/novo');

    await preencherComCadastros(usuario);

    expect(screen.getByRole('textbox', { name: 'Valor' })).toHaveValue('249,90');
    expect(screen.getByText('Preço de cadastro: R$ 249,90.')).toBeInTheDocument();
    expect(screen.getByText('2 de 2 seções completas')).toBeInTheDocument();
    await usuario.click(botaoCriar());

    await waitFor(() => expect(envios).toHaveLength(1));
    expect(envios[0]?.corpo).toEqual({ cliente_id: MARIA.id, produto_id: CURSO.id, valor: 249.9 });
    expect(await screen.findByText('Pedido criado')).toBeInTheDocument();
    await waitFor(() => expect(router.state.location.pathname).toBe(`/pedidos/${CRIADO.id}`));
    expect(await screen.findByRole('dialog', { name: /Pedido #ABC123/ })).toBeInTheDocument();
    // A linha do pedido novo entra com o destaque que se apaga.
    await waitFor(() =>
      expect(screen.getByRole('link', { name: '#ABC123' }).closest('tr')).toHaveAttribute(
        'data-destacada',
        'true',
      ),
    );
  });

  it('o texto digitado sem escolher é o valor do campo e vai em texto, sem opção de cadastrar', async () => {
    const envios = servirCadastros();
    const usuario = userEvent.setup();
    renderizarPedidos('/pedidos/novo');

    await usuario.type(campoCliente(), 'Pedro Alves');
    expect(
      await screen.findByText('Cliente novo. Cadastro feito ao criar o pedido.'),
    ).toBeInTheDocument();
    expect(screen.queryByRole('option')).not.toBeInTheDocument();
    await usuario.tab();
    await digitar(usuario, campoProduto(), 'Teclado');

    expect(screen.queryByText('Campo obrigatório.')).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Cliente (completa)' })).toBeInTheDocument();
    expect(screen.getByText('1 de 2 seções completas')).toBeInTheDocument();
    expect(botaoCriar()).toBeDisabled();
    await usuario.type(screen.getByRole('textbox', { name: 'Valor' }), '8990');
    expect(screen.getByText('2 de 2 seções completas')).toBeInTheDocument();
    await usuario.click(botaoCriar());

    await waitFor(() => expect(envios).toHaveLength(1));
    expect(envios[0]?.corpo).toEqual({ cliente: 'Pedro Alves', produto: 'Teclado', valor: 89.9 });
  });

  it('texto igual ao nome de um produto da lista não preenche o valor e vai em texto', async () => {
    const envios = servirCadastros();
    const usuario = userEvent.setup();
    renderizarPedidos('/pedidos/novo');

    await escolher(usuario, campoCliente(), 'Maria', /maria@exemplo\.com/);
    await digitar(usuario, campoProduto(), 'Curso de Excel');

    const valor = screen.getByRole('textbox', { name: 'Valor' });
    expect(valor).toHaveValue('');
    expect(screen.queryByText(/Preço de cadastro/)).not.toBeInTheDocument();
    await usuario.type(valor, '20000');
    await usuario.click(botaoCriar());

    await waitFor(() => expect(envios).toHaveLength(1));
    expect(envios[0]?.corpo).toEqual({
      cliente_id: MARIA.id,
      produto: 'Curso de Excel',
      valor: 200,
    });
  });

  it('campo apagado volta a ser obrigatório', async () => {
    servirCadastros();
    const usuario = userEvent.setup();
    renderizarPedidos('/pedidos/novo');

    await digitar(usuario, campoCliente(), 'Pedro');
    await usuario.clear(campoCliente());
    await usuario.tab();

    expect(campoCliente()).toHaveAccessibleDescription('Campo obrigatório.');
    expect(screen.getByText('0 de 2 seções completas')).toBeInTheDocument();
  });

  it('a busca espera 500 ms sem tecla: várias teclas seguidas fazem uma consulta só', async () => {
    vi.useFakeTimers();
    const { buscasDeClientes } = servirCadastros();
    renderizarPedidos('/pedidos/novo');
    await act(() => vi.advanceTimersByTimeAsync(0));
    const campo = campoCliente();
    const comTermo = () =>
      buscasDeClientes.filter(
        (url) => url.searchParams.get('busca') || url.searchParams.get('nome'),
      );

    for (const texto of ['M', 'Ma', 'Mar', 'Mari', 'Maria']) {
      fireEvent.change(campo, { target: { value: texto } });
      await act(() => vi.advanceTimersByTimeAsync(100));
    }
    await act(() => vi.advanceTimersByTimeAsync(390));
    expect(comTermo()).toHaveLength(0);

    await act(() => vi.advanceTimersByTimeAsync(10));
    // Uma rodada para o termo: a busca por trecho e a dos homônimos de nome igual.
    expect(comTermo().map((url) => url.searchParams.toString())).toEqual([
      'tamanho=20&busca=Maria',
      'tamanho=100&nome=Maria',
    ]);
  });

  it('homônimos aparecem todos, com a segunda linha que diferencia', async () => {
    servirCadastros({ clientes: [MARIA, OUTRA_MARIA] });
    const usuario = userEvent.setup();
    renderizarPedidos('/pedidos/novo');

    await usuario.type(campoCliente(), 'Maria Souza');

    const opcoes = await screen.findAllByRole('option', { name: /Maria Souza/ });
    await waitFor(() => expect(screen.queryByText('Buscando…')).not.toBeInTheDocument());
    expect(opcoes).toHaveLength(2);
    expect(opcoes[0]).toHaveTextContent('maria@exemplo.com');
    expect(opcoes[1]).toHaveTextContent('Sem e-mail');
  });

  it('digitar depois de escolher volta a ser texto', async () => {
    const envios = servirCadastros();
    const usuario = userEvent.setup();
    renderizarPedidos('/pedidos/novo');
    await preencherComCadastros(usuario);

    await usuario.type(campoCliente(), ' Lima');
    await usuario.tab();

    expect(screen.getByText('2 de 2 seções completas')).toBeInTheDocument();
    await usuario.click(botaoCriar());
    await waitFor(() => expect(envios).toHaveLength(1));
    expect(envios[0]?.corpo).toEqual({
      cliente: 'Maria Souza Lima',
      produto_id: CURSO.id,
      valor: 249.9,
    });
  });

  it('valida o valor com as mensagens do backend', async () => {
    servirCadastros();
    const usuario = userEvent.setup();
    renderizarPedidos('/pedidos/novo');
    const valor = await screen.findByRole('textbox', { name: 'Valor' });

    await usuario.type(valor, '0');
    await usuario.tab();
    expect(await screen.findByText('Valor deve ser maior que zero.')).toBeInTheDocument();

    await usuario.clear(valor);
    expect(await screen.findByText('Campo obrigatório.')).toBeInTheDocument();
  });

  it('durante o envio o botão mostra "Criando…" e não envia de novo', async () => {
    const envios = servirCadastros();
    servidor.use(
      rede.post('/api/orders', async ({ request }) => {
        envios.push({ corpo: await request.json(), chave: null });
        await delay('infinite');
        return HttpResponse.json(CRIADO, { status: 201 });
      }),
    );
    const usuario = userEvent.setup();
    renderizarPedidos('/pedidos/novo');
    await preencherComCadastros(usuario);

    await usuario.click(botaoCriar());

    const botao = await screen.findByRole('button', { name: 'Criando…' });
    expect(botao).toBeDisabled();
    expect(botao).toHaveAttribute('aria-busy', 'true');
    await usuario.click(botao);
    expect(envios).toHaveLength(1);
  });

  it('o reenvio depois de erro de rede usa a mesma Idempotency-Key', async () => {
    const envios = servirCadastros();
    servidor.use(
      rede.post(
        '/api/orders',
        async ({ request }) => {
          envios.push({
            corpo: await request.json(),
            chave: request.headers.get('Idempotency-Key'),
          });
          return HttpResponse.error();
        },
        { once: true },
      ),
    );
    const usuario = userEvent.setup();
    renderizarPedidos('/pedidos/novo');
    await preencherComCadastros(usuario);

    await usuario.click(botaoCriar());
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Sem conexão com o servidor. Conferir a conexão e tentar novamente.',
    );
    await usuario.click(botaoCriar());

    await waitFor(() => expect(envios).toHaveLength(2));
    expect(envios[0]?.chave).toMatch(/^[0-9a-f-]{36}$/);
    expect(envios[1]?.chave).toBe(envios[0]?.chave);
  });

  it('422 de nome ambíguo reabre o seletor com os candidatos para escolher o id', async () => {
    const envios = servirCadastros({ clientes: [] });
    servidor.use(
      rede.post(
        '/api/orders',
        async ({ request }) => {
          envios.push({ corpo: await request.json(), chave: null });
          return HttpResponse.json(
            {
              title: 'Mais de um cliente com esse nome.',
              status: 422,
              detail: 'Informar cliente_id.',
              codigo: 'pedido.cliente_ambiguo',
              campo: 'cliente',
              candidatos: [MARIA, OUTRA_MARIA],
            },
            { status: 422 },
          );
        },
        { once: true },
      ),
    );
    const usuario = userEvent.setup();
    renderizarPedidos('/pedidos/novo');
    await digitar(usuario, campoCliente(), 'Maria Souza');
    await escolher(usuario, campoProduto(), 'Curso', /Curso de Excel/);

    await usuario.click(botaoCriar());
    await waitFor(() => expect(envios).toHaveLength(1));
    expect(envios[0]?.corpo).toEqual({
      cliente: 'Maria Souza',
      produto_id: CURSO.id,
      valor: 249.9,
    });

    expect(
      await screen.findByText('Mais de um cliente com esse nome. Selecionar o cliente na lista.'),
    ).toBeInTheDocument();
    expect(campoCliente()).toHaveAttribute('aria-expanded', 'true');
    const lista = screen.getByRole('listbox', { name: 'Cliente' });
    expect(within(lista).getAllByRole('option')).toHaveLength(2);
    expect(botaoCriar()).toBeDisabled();

    await usuario.click(within(lista).getByRole('option', { name: /Sem e-mail/ }));
    await usuario.click(botaoCriar());

    await waitFor(() => expect(envios).toHaveLength(2));
    expect(envios[1]?.corpo).toEqual({
      cliente_id: OUTRA_MARIA.id,
      produto_id: CURSO.id,
      valor: 249.9,
    });
  });

  it('erro de validação da API cai no campo pelo nome, e 404 do cadastro no campo dele', async () => {
    servirCadastros();
    servidor.use(
      rede.post(
        '/api/orders',
        () =>
          HttpResponse.json(
            {
              title: 'Dados inválidos.',
              status: 400,
              errors: { valor: ['Valor acima do limite de R$ 9.999.999.999,99.'] },
            },
            { status: 400 },
          ),
        { once: true },
      ),
      rede.post(
        '/api/orders',
        () =>
          HttpResponse.json(
            { title: 'Produto não encontrado.', status: 404, codigo: 'produto.nao_encontrado' },
            { status: 404 },
          ),
        { once: true },
      ),
    );
    const usuario = userEvent.setup();
    renderizarPedidos('/pedidos/novo');
    await preencherComCadastros(usuario);

    await usuario.click(botaoCriar());
    expect(screen.getByRole('textbox', { name: 'Valor' })).toHaveAccessibleDescription(
      /Valor acima do limite de R\$ 9\.999\.999\.999,99\./,
    );
    await usuario.click(botaoCriar());

    await waitFor(() =>
      expect(campoProduto()).toHaveAccessibleDescription('Produto não encontrado.'),
    );
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('sair com dados preenchidos pede confirmação dentro da página', async () => {
    servirCadastros();
    const usuario = userEvent.setup();
    const { router } = renderizarPedidos('/pedidos/novo');
    await escolher(usuario, campoCliente(), 'Maria', /maria@exemplo\.com/);

    await usuario.click(screen.getByRole('button', { name: 'Cancelar' }));
    const dialogo = await screen.findByRole('alertdialog', { name: 'Sair sem criar o pedido?' });
    await usuario.click(within(dialogo).getByRole('button', { name: 'Continuar editando' }));
    expect(router.state.location.pathname).toBe('/pedidos/novo');
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();

    // O menu e o voltar do navegador passam pelo mesmo bloqueio.
    void router.navigate('/clientes');
    await usuario.click(await screen.findByRole('button', { name: 'Descartar pedido' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/clientes'));
  });

  it('sair sem dados não pergunta', async () => {
    servirCadastros();
    const usuario = userEvent.setup();
    const { router } = renderizarPedidos('/pedidos/novo');

    await usuario.click(await screen.findByRole('button', { name: 'Cancelar' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/pedidos'));
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();
  });
});
