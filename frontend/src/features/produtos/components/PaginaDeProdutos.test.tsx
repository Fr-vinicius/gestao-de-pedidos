import { screen, waitFor, within } from '@testing-library/react';
import userEvent, { type UserEvent } from '@testing-library/user-event';
import { delay, http as rede, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';

import { renderizarRotas } from '@/shared/testes/renderizar';
import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { PaginaDeProdutos } from './PaginaDeProdutos';

usarServidorDeTeste();

interface ProdutoDaApi {
  id: string;
  nome: string;
  preco: number;
  criado_em: string;
}

const CURSO: ProdutoDaApi = {
  id: '0193f6a4-0000-7000-8000-000000000001',
  nome: 'Curso de Excel',
  preco: 249.9,
  criado_em: '2026-12-10T13:00:00.000Z',
};
const MOUSE: ProdutoDaApi = {
  id: '0193f6a4-0000-7000-8000-000000000002',
  nome: 'Mouse sem fio',
  preco: 1234.56,
  criado_em: '2026-12-10T13:00:00.000Z',
};
const NOVO: ProdutoDaApi = {
  id: '0193f6a4-0000-7000-8000-000000000009',
  nome: 'Teclado',
  preco: 199,
  criado_em: '2026-12-16T10:00:00.000Z',
};

interface Envio {
  metodo: string;
  caminho: string;
  corpo: unknown;
  chave: string | null;
}

/** A API de produtos sobre uma lista em memória, como a de clientes: lista, cadastra, altera e exclui. */
function servirProdutos({
  produtos = [CURSO, MOUSE],
  comPedido = [] as string[],
}: { produtos?: ProdutoDaApi[]; comPedido?: string[] } = {}) {
  const banco = [...produtos];
  const envios: Envio[] = [];
  const consultas: URL[] = [];
  servidor.use(
    rede.get('/api/products', ({ request }) => {
      const url = new URL(request.url);
      consultas.push(url);
      const busca = (url.searchParams.get('busca') ?? '').toLowerCase();
      const lista = banco.filter((produto) => produto.nome.toLowerCase().includes(busca));
      return HttpResponse.json(lista, {
        headers: {
          'X-Total-Count': String(lista.length),
          'X-Pagina': url.searchParams.get('pagina') ?? '1',
          'X-Tamanho': url.searchParams.get('tamanho') ?? '100',
        },
      });
    }),
    rede.post('/api/products', async ({ request }) => {
      const corpo = (await request.json()) as { nome: string; preco: number };
      envios.push({
        metodo: 'POST',
        caminho: '/products',
        corpo,
        chave: request.headers.get('Idempotency-Key'),
      });
      const criado = { ...NOVO, ...corpo };
      banco.push(criado);
      return HttpResponse.json(criado, { status: 201 });
    }),
    rede.put('/api/products/:id', async ({ request, params }) => {
      const corpo = (await request.json()) as { nome: string; preco: number };
      envios.push({ metodo: 'PUT', caminho: `/products/${String(params.id)}`, corpo, chave: null });
      const indice = banco.findIndex((produto) => produto.id === params.id);
      const alterado = { ...(banco[indice] as ProdutoDaApi), ...corpo };
      banco[indice] = alterado;
      return HttpResponse.json(alterado);
    }),
    rede.delete('/api/products/:id', ({ params }) => {
      const id = String(params.id);
      envios.push({ metodo: 'DELETE', caminho: `/products/${id}`, corpo: null, chave: null });
      if (comPedido.includes(id)) {
        return HttpResponse.json(
          { title: 'Produto com pedidos não pode ser excluído.', codigo: 'produto.com_pedidos' },
          { status: 409 },
        );
      }
      const indice = banco.findIndex((produto) => produto.id === id);
      if (indice === -1) {
        return HttpResponse.json(
          { title: 'Produto não encontrado.', codigo: 'produto.nao_encontrado' },
          { status: 404 },
        );
      }
      banco.splice(indice, 1);
      return new HttpResponse(null, { status: 204 });
    }),
  );
  return { banco, envios, consultas };
}

function renderizar(caminho = '/produtos') {
  return renderizarRotas(
    [
      {
        path: '/produtos',
        element: <PaginaDeProdutos />,
      },
    ],
    caminho,
  );
}

const linhas = () => screen.getAllByRole('row').slice(1);
const dialogo = () => screen.getByRole('dialog');
const campoNome = () => within(dialogo()).getByRole('textbox', { name: 'Nome' });
const campoPreco = () => within(dialogo()).getByRole('textbox', { name: 'Preço' });
const botaoSalvar = () =>
  within(dialogo()).getByRole('button', { name: /Salvar produto|Salvando…/ });

async function pedirExclusao(usuario: UserEvent, nome: string) {
  await usuario.click(await screen.findByRole('button', { name: `Excluir ${nome}` }));
  return screen.getByRole('alertdialog', { name: `Excluir produto ${nome}?` });
}

describe('lista de produtos', () => {
  it('título com "Novo produto" na mesma linha, a busca embaixo e a tabela com as colunas do cadastro', async () => {
    servirProdutos();
    renderizar();

    const titulo = await screen.findByRole('heading', { level: 1, name: 'Produtos' });
    const cabecalho = titulo.closest('header') as HTMLElement;
    expect(within(cabecalho).getByRole('button', { name: 'Novo produto' })).toBeInTheDocument();
    expect(cabecalho).not.toContainElement(
      screen.getByRole('searchbox', { name: 'Buscar produto por nome' }),
    );
    expect(await screen.findByText('2 produtos')).toBeInTheDocument();
    expect(screen.getAllByRole('columnheader').map((coluna) => coluna.textContent)).toEqual([
      'Nome',
      'Preço',
      'Cadastrado em',
      'Ações',
    ]);
  });

  it('mostra nome, preço em reais à direita e as ações com o nome', async () => {
    servirProdutos();
    renderizar();

    expect(await screen.findByText('2 produtos')).toBeInTheDocument();
    const [, mouse] = linhas() as HTMLElement[];
    const preco = within(mouse as HTMLElement).getByText('R$ 1.234,56');
    expect(preco.className).toMatch(/direita/);
    expect(screen.getByRole('columnheader', { name: 'Preço' }).className).toMatch(/direita/);
    expect(screen.getByRole('button', { name: 'Editar Curso de Excel' })).toBeInTheDocument();
  });

  it('primeira carga com esqueleto, vazio com a ação, e a busca na URL', async () => {
    servirProdutos({ produtos: [] });
    servidor.use(
      rede.get(
        '/api/products',
        async () => {
          await delay(50);
          return HttpResponse.json([], {
            headers: { 'X-Total-Count': '0', 'X-Pagina': '1', 'X-Tamanho': '20' },
          });
        },
        { once: true },
      ),
    );
    const { router } = renderizar();

    expect(await screen.findByText('Carregando produtos…')).toBeInTheDocument();
    expect(linhas()).toHaveLength(5);
    expect(await screen.findByText('Nenhum produto ainda.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Cadastrar produto' })).toBeInTheDocument();

    await userEvent.type(screen.getByRole('searchbox', { name: 'Buscar produto por nome' }), 'te');
    await waitFor(() => expect(router.state.location.search).toBe('?busca=te'));
    expect(await screen.findByText('Nenhum produto encontrado para "te".')).toBeInTheDocument();
  });

  it('a ordem pela coluna fica na URL, volta à primeira página e inverte no segundo clique', async () => {
    const { consultas } = servirProdutos();
    const { router } = renderizar('/produtos?pagina=2&busca=e');
    await screen.findByText('2 produtos');
    expect(consultas[0]?.searchParams.get('ordem')).toBe('nome:asc');

    await userEvent.click(screen.getByRole('button', { name: 'Preço' }));
    expect(router.state.location.search).toBe('?busca=e&ordem=preco%3Adesc');
    expect(screen.getByRole('columnheader', { name: 'Preço' })).toHaveAttribute(
      'aria-sort',
      'descending',
    );
    await waitFor(() => expect(consultas.at(-1)?.searchParams.get('ordem')).toBe('preco:desc'));
    expect(consultas.at(-1)?.searchParams.get('pagina')).toBe('1');
    expect(consultas.at(-1)?.searchParams.get('busca')).toBe('e');

    await userEvent.click(screen.getByRole('button', { name: 'Preço' }));
    expect(router.state.location.search).toBe('?busca=e&ordem=preco%3Aasc');
    await waitFor(() => expect(consultas.at(-1)?.searchParams.get('ordem')).toBe('preco:asc'));

    await userEvent.click(screen.getByRole('button', { name: 'Cadastrado em' }));
    await waitFor(() => expect(consultas.at(-1)?.searchParams.get('ordem')).toBe('criado_em:desc'));
  });

  it('erro na lista aparece no bloco da lista, com tentar novamente', async () => {
    servirProdutos();
    servidor.use(rede.get('/api/products', () => HttpResponse.error(), { once: true }));
    renderizar();

    expect(await screen.findByText(/Não foi possível carregar os produtos\./)).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Tentar novamente' }));

    expect(await screen.findByText('2 produtos')).toBeInTheDocument();
  });
});

describe('cadastro e alteração de produto', () => {
  it('nome e preço obrigatórios, com a mensagem do backend para o preço zero', async () => {
    servirProdutos();
    const usuario = userEvent.setup();
    renderizar();
    await usuario.click(await screen.findByRole('button', { name: 'Novo produto' }));

    expect(screen.getByRole('dialog', { name: 'Novo produto' })).toBeInTheDocument();
    expect(botaoSalvar()).toBeDisabled();
    await usuario.type(campoNome(), 'Teclado');
    await usuario.type(campoPreco(), '0');
    await usuario.tab();

    expect(campoPreco()).toHaveAccessibleDescription('Valor deve ser maior que zero.');
    expect(botaoSalvar()).toBeDisabled();
  });

  it('salva o preço como número, com a Idempotency-Key, e destaca o produto novo', async () => {
    const { envios } = servirProdutos();
    const usuario = userEvent.setup();
    const { clienteDeConsultas } = renderizar();
    clienteDeConsultas.setQueryData(['produtos', 'busca', 'tec'], []);
    await usuario.click(await screen.findByRole('button', { name: 'Novo produto' }));

    await usuario.type(campoNome(), 'Teclado');
    await usuario.type(campoPreco(), '19990');
    expect(campoPreco()).toHaveValue('199,90');
    await usuario.click(botaoSalvar());

    expect(await screen.findByText('Produto criado')).toBeInTheDocument();
    expect(envios).toEqual([
      {
        metodo: 'POST',
        caminho: '/products',
        corpo: { nome: 'Teclado', preco: 199.9 },
        chave: expect.stringMatching(/^[0-9a-f-]{36}$/) as unknown as string,
      },
    ]);
    expect(await screen.findByRole('row', { name: /Teclado/ })).toHaveAttribute(
      'data-destacada',
      'true',
    );
    expect(clienteDeConsultas.getQueryState(['produtos', 'busca', 'tec'])?.isInvalidated).toBe(
      true,
    );
  });

  it('o reenvio depois de erro de rede usa a mesma Idempotency-Key', async () => {
    const { envios } = servirProdutos();
    servidor.use(
      rede.post(
        '/api/products',
        async ({ request }) => {
          envios.push({
            metodo: 'POST',
            caminho: '/products',
            corpo: await request.json(),
            chave: request.headers.get('Idempotency-Key'),
          });
          return HttpResponse.error();
        },
        { once: true },
      ),
    );
    const usuario = userEvent.setup();
    renderizar();
    await usuario.click(await screen.findByRole('button', { name: 'Novo produto' }));
    await usuario.type(campoNome(), 'Teclado');
    await usuario.type(campoPreco(), '19900');

    await usuario.click(botaoSalvar());
    expect(await within(dialogo()).findByRole('alert')).toHaveTextContent(
      'Sem conexão com o servidor.',
    );
    await usuario.click(botaoSalvar());

    expect(await screen.findByText('Produto criado')).toBeInTheDocument();
    expect(envios).toHaveLength(2);
    expect(envios[1]?.chave).toBe(envios[0]?.chave);
  });

  it('erro de validação do preço vindo da API cai no campo Preço', async () => {
    servirProdutos();
    servidor.use(
      rede.put('/api/products/:id', () =>
        HttpResponse.json(
          {
            title: 'Dados inválidos.',
            status: 400,
            errors: { preco: ['Valor acima do limite de R$ 9.999.999.999,99.'] },
          },
          { status: 400 },
        ),
      ),
    );
    const usuario = userEvent.setup();
    renderizar();
    await usuario.click(await screen.findByRole('button', { name: 'Editar Mouse sem fio' }));

    await usuario.click(botaoSalvar());

    await waitFor(() =>
      expect(campoPreco()).toHaveAccessibleDescription(
        'Valor acima do limite de R$ 9.999.999.999,99.',
      ),
    );
  });

  it('a alteração abre com os dados da linha e envia o PUT', async () => {
    const { envios } = servirProdutos();
    const usuario = userEvent.setup();
    renderizar();
    await usuario.click(await screen.findByRole('button', { name: 'Editar Curso de Excel' }));

    expect(screen.getByRole('dialog', { name: 'Editar produto' })).toBeInTheDocument();
    expect(campoPreco()).toHaveValue('249,90');
    await usuario.clear(campoNome());
    await usuario.type(campoNome(), 'Curso de Excel avançado');
    await usuario.click(botaoSalvar());

    expect(await screen.findByText('Produto alterado')).toBeInTheDocument();
    expect(envios).toEqual([
      {
        metodo: 'PUT',
        caminho: `/products/${CURSO.id}`,
        corpo: { nome: 'Curso de Excel avançado', preco: 249.9 },
        chave: null,
      },
    ]);
  });

  it('fechar com o preço alterado pede confirmação', async () => {
    servirProdutos();
    const usuario = userEvent.setup();
    renderizar();
    await usuario.click(await screen.findByRole('button', { name: 'Editar Curso de Excel' }));

    await usuario.type(campoPreco(), '1');
    await usuario.click(within(dialogo()).getByRole('button', { name: 'Fechar' }));

    expect(
      screen.getByRole('alertdialog', { name: 'Sair sem salvar o produto?' }),
    ).toBeInTheDocument();
  });
});

describe('exclusão de produto', () => {
  it('confirmada, exclui e a lista se atualiza', async () => {
    servirProdutos();
    const usuario = userEvent.setup();
    renderizar();

    const confirmacao = await pedirExclusao(usuario, 'Mouse sem fio');
    await usuario.click(within(confirmacao).getByRole('button', { name: 'Excluir produto' }));

    expect(await screen.findByText('Produto excluído')).toBeInTheDocument();
    await waitFor(() => expect(screen.getByText('1 produto')).toBeInTheDocument());
  });

  it('produto com pedido: o 409 aparece no diálogo, que continua aberto', async () => {
    servirProdutos({ comPedido: [CURSO.id] });
    const usuario = userEvent.setup();
    renderizar();

    const confirmacao = await pedirExclusao(usuario, 'Curso de Excel');
    await usuario.click(within(confirmacao).getByRole('button', { name: 'Excluir produto' }));

    expect(await within(confirmacao).findByRole('alert')).toHaveTextContent(
      'Produto com pedidos não pode ser excluído.',
    );
    expect(screen.getByRole('alertdialog')).toBeInTheDocument();
  });

  it('produto que já não existe: fecha e o toast diz o que houve', async () => {
    const { banco } = servirProdutos();
    const usuario = userEvent.setup();
    renderizar();

    const confirmacao = await pedirExclusao(usuario, 'Curso de Excel');
    banco.splice(0, 1);
    await usuario.click(within(confirmacao).getByRole('button', { name: 'Excluir produto' }));

    expect(await screen.findByText('Produto não encontrado.')).toBeInTheDocument();
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();
    await waitFor(() => expect(screen.getByText('1 produto')).toBeInTheDocument());
  });
});
