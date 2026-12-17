import { screen, waitFor, within } from '@testing-library/react';
import userEvent, { type UserEvent } from '@testing-library/user-event';
import { delay, http as rede, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';

import { renderizarRotas } from '@/shared/testes/renderizar';
import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { PaginaDeClientes } from './PaginaDeClientes';

usarServidorDeTeste();

interface ClienteDaApi {
  id: string;
  nome: string;
  email: string | null;
  criado_em: string;
}

const ANA: ClienteDaApi = {
  id: '0193f6a3-0000-7000-8000-000000000001',
  nome: 'Ana Reis',
  email: null,
  criado_em: '2026-12-10T13:00:00.000Z',
};
const MARIA: ClienteDaApi = {
  id: '0193f6a3-0000-7000-8000-000000000002',
  nome: 'Maria Souza',
  email: 'maria@exemplo.com',
  criado_em: '2026-12-10T13:00:00.000Z',
};
const OUTRA_MARIA: ClienteDaApi = {
  id: '0193f6a3-0000-7000-8000-000000000003',
  nome: 'Maria Souza',
  email: 'maria.souza@exemplo.com',
  criado_em: '2026-12-15T09:20:00.000Z',
};
const NOVA: ClienteDaApi = {
  id: '0193f6a3-0000-7000-8000-000000000009',
  nome: 'Beatriz Lima',
  email: null,
  criado_em: '2026-12-16T10:00:00.000Z',
};

interface Envio {
  metodo: string;
  caminho: string;
  corpo: unknown;
  chave: string | null;
}

/**
 * A API de clientes sobre uma lista em memória: a lista filtra e pagina como a API, o POST cadastra,
 * o PUT altera, e o DELETE exclui (ou responde 409 para quem está em `comPedido`). Cada escrita fica
 * em `envios`, e cada consulta da lista em `consultas`.
 */
function servirClientes({
  clientes = [ANA, MARIA, OUTRA_MARIA],
  total,
  comPedido = [] as string[],
}: { clientes?: ClienteDaApi[]; total?: number; comPedido?: string[] } = {}) {
  const banco = [...clientes];
  const envios: Envio[] = [];
  const consultas: URL[] = [];
  servidor.use(
    rede.get('/api/customers', ({ request }) => {
      const url = new URL(request.url);
      consultas.push(url);
      const busca = (url.searchParams.get('busca') ?? '').toLowerCase();
      const lista = banco.filter((cliente) => cliente.nome.toLowerCase().includes(busca));
      return HttpResponse.json(lista, {
        headers: {
          'X-Total-Count': String(total ?? lista.length),
          'X-Pagina': url.searchParams.get('pagina') ?? '1',
          'X-Tamanho': url.searchParams.get('tamanho') ?? '100',
        },
      });
    }),
    rede.post('/api/customers', async ({ request }) => {
      const corpo = (await request.json()) as { nome: string; email: string | null };
      envios.push({
        metodo: 'POST',
        caminho: '/customers',
        corpo,
        chave: request.headers.get('Idempotency-Key'),
      });
      const criado = { ...NOVA, ...corpo };
      banco.push(criado);
      return HttpResponse.json(criado, { status: 201 });
    }),
    rede.put('/api/customers/:id', async ({ request, params }) => {
      const corpo = (await request.json()) as { nome: string; email: string | null };
      envios.push({
        metodo: 'PUT',
        caminho: `/customers/${String(params.id)}`,
        corpo,
        chave: null,
      });
      const indice = banco.findIndex((cliente) => cliente.id === params.id);
      const alterado = { ...(banco[indice] as ClienteDaApi), ...corpo };
      banco[indice] = alterado;
      return HttpResponse.json(alterado);
    }),
    rede.delete('/api/customers/:id', ({ params }) => {
      const id = String(params.id);
      envios.push({ metodo: 'DELETE', caminho: `/customers/${id}`, corpo: null, chave: null });
      if (comPedido.includes(id)) {
        return HttpResponse.json(
          { title: 'Cliente com pedidos não pode ser excluído.', codigo: 'cliente.com_pedidos' },
          { status: 409 },
        );
      }
      const indice = banco.findIndex((cliente) => cliente.id === id);
      if (indice === -1) {
        return HttpResponse.json(
          { title: 'Cliente não encontrado.', codigo: 'cliente.nao_encontrado' },
          { status: 404 },
        );
      }
      banco.splice(indice, 1);
      return new HttpResponse(null, { status: 204 });
    }),
  );
  return { banco, envios, consultas };
}

function renderizar(caminho = '/clientes') {
  return renderizarRotas(
    [
      {
        path: '/clientes',
        element: <PaginaDeClientes />,
      },
    ],
    caminho,
  );
}

const linhas = () => screen.getAllByRole('row').slice(1);
const dialogo = () => screen.getByRole('dialog');
const campoNome = () => within(dialogo()).getByRole('textbox', { name: 'Nome' });
const campoEmail = () => within(dialogo()).getByRole('textbox', { name: 'E-mail' });
const botaoSalvar = () =>
  within(dialogo()).getByRole('button', { name: /Salvar cliente|Salvando…/ });

async function abrirNovo(usuario: UserEvent) {
  await usuario.click(await screen.findByRole('button', { name: 'Novo cliente' }));
  return screen.getByRole('dialog', { name: 'Novo cliente' });
}

describe('lista de clientes', () => {
  it('título com "Novo cliente" na mesma linha, a busca embaixo e a tabela com as colunas do cadastro', async () => {
    servirClientes();
    renderizar();

    const titulo = await screen.findByRole('heading', { level: 1, name: 'Clientes' });
    const cabecalho = titulo.closest('header') as HTMLElement;
    expect(within(cabecalho).getByRole('button', { name: 'Novo cliente' })).toBeInTheDocument();
    expect(cabecalho).not.toContainElement(
      screen.getByRole('searchbox', { name: 'Buscar cliente por nome' }),
    );
    expect(await screen.findByText('3 clientes')).toBeInTheDocument();
    expect(screen.getAllByRole('columnheader').map((coluna) => coluna.textContent)).toEqual([
      'Nome',
      'E-mail',
      'Cadastrado em',
      'Ações',
    ]);
  });

  it('mostra nome, e-mail (ou travessão) e as ações com o nome; homônimos são linhas separadas', async () => {
    servirClientes();
    renderizar();

    expect(await screen.findByText('3 clientes')).toBeInTheDocument();
    expect(screen.getByRole('heading', { level: 1, name: 'Clientes' })).toBeInTheDocument();
    const [ana, maria, outraMaria] = linhas() as HTMLElement[];
    expect(within(ana as HTMLElement).getByText('—')).toBeInTheDocument();
    expect(within(maria as HTMLElement).getByText('maria@exemplo.com')).toBeInTheDocument();
    expect(
      within(outraMaria as HTMLElement).getByText('maria.souza@exemplo.com'),
    ).toBeInTheDocument();
    expect(screen.getAllByRole('button', { name: 'Editar Maria Souza' })).toHaveLength(2);
    expect(screen.getByRole('button', { name: 'Excluir Ana Reis' })).toBeInTheDocument();
  });

  it('primeira carga mostra o esqueleto no formato da tabela', async () => {
    servirClientes();
    servidor.use(
      rede.get('/api/customers', async () => {
        await delay('infinite');
        return HttpResponse.json([]);
      }),
    );
    renderizar();

    expect(await screen.findByText('Carregando clientes…')).toBeInTheDocument();
    expect(screen.getByRole('region', { name: 'Clientes' })).toContainElement(
      screen.getByRole('table'),
    );
    expect(linhas()).toHaveLength(5);
  });

  it('sem cliente nenhum, o vazio oferece o cadastro', async () => {
    servirClientes({ clientes: [] });
    const usuario = userEvent.setup();
    renderizar();

    expect(await screen.findByText('Nenhum cliente ainda.')).toBeInTheDocument();
    await usuario.click(screen.getByRole('button', { name: 'Cadastrar cliente' }));

    expect(screen.getByRole('dialog', { name: 'Novo cliente' })).toBeInTheDocument();
  });

  it('busca sem resultado mostra o termo e limpa os filtros', async () => {
    servirClientes();
    const { router } = renderizar('/clientes?busca=zz');

    expect(await screen.findByText('Nenhum cliente encontrado para "zz".')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Limpar filtros' }));

    expect(router.state.location.search).toBe('');
    expect(await screen.findByText('3 clientes')).toBeInTheDocument();
  });

  it('erro na lista aparece no bloco da lista, com tentar novamente', async () => {
    servirClientes();
    servidor.use(rede.get('/api/customers', () => HttpResponse.error(), { once: true }));
    renderizar();

    expect(await screen.findByText(/Não foi possível carregar os clientes\./)).toBeInTheDocument();
    expect(screen.getByRole('searchbox')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Tentar novamente' }));

    expect(await screen.findByText('3 clientes')).toBeInTheDocument();
  });

  it('a busca vai para a URL depois da pausa e volta para a primeira página', async () => {
    const { consultas } = servirClientes();
    const { router } = renderizar('/clientes?pagina=2');
    await screen.findByText('3 clientes');

    await userEvent.type(screen.getByRole('searchbox', { name: 'Buscar cliente por nome' }), 'mar');

    await waitFor(() => expect(router.state.location.search).toBe('?busca=mar'));
    await waitFor(() => expect(consultas.at(-1)?.searchParams.get('busca')).toBe('mar'));
    expect(consultas.at(-1)?.searchParams.get('pagina')).toBe('1');
  });

  it('a ordem pela coluna fica na URL, volta à primeira página e inverte no segundo clique', async () => {
    const { consultas } = servirClientes();
    const { router } = renderizar('/clientes?pagina=2');
    await screen.findByText('3 clientes');
    expect(consultas[0]?.searchParams.get('ordem')).toBe('nome:asc');
    expect(screen.getByRole('columnheader', { name: 'Nome' })).toHaveAttribute(
      'aria-sort',
      'ascending',
    );

    await userEvent.click(screen.getByRole('button', { name: 'Cadastrado em' }));
    expect(router.state.location.search).toBe('?ordem=data%3Adesc');
    expect(screen.getByRole('columnheader', { name: 'Cadastrado em' })).toHaveAttribute(
      'aria-sort',
      'descending',
    );
    expect(screen.getByRole('columnheader', { name: 'Nome' })).toHaveAttribute('aria-sort', 'none');
    await waitFor(() => expect(consultas.at(-1)?.searchParams.get('ordem')).toBe('criado_em:desc'));
    expect(consultas.at(-1)?.searchParams.get('pagina')).toBe('1');

    await userEvent.click(screen.getByRole('button', { name: 'E-mail' }));
    expect(router.state.location.search).toBe('?ordem=email%3Aasc');
    await userEvent.click(screen.getByRole('button', { name: 'E-mail' }));
    expect(router.state.location.search).toBe('?ordem=email%3Adesc');
    await waitFor(() => expect(consultas.at(-1)?.searchParams.get('ordem')).toBe('email:desc'));

    await userEvent.click(screen.getByRole('button', { name: 'Nome' }));
    expect(router.state.location.search).toBe('');
  });

  it('a paginação usa os totais dos headers e põe a página na URL', async () => {
    const { consultas } = servirClientes({ total: 45 });
    const { router } = renderizar();

    expect(await screen.findByText('1–20 de 45')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Ir para a próxima página' }));

    expect(router.state.location.search).toBe('?pagina=2');
    await waitFor(() => expect(consultas.at(-1)?.searchParams.get('pagina')).toBe('2'));
  });
});

describe('cadastro de cliente', () => {
  it('abre só com os campos, sem título de seção nem contagem, e o salvar espera o nome', async () => {
    servirClientes();
    const usuario = userEvent.setup();
    renderizar();

    const modal = await abrirNovo(usuario);

    expect(within(modal).queryByRole('region')).not.toBeInTheDocument();
    expect(within(modal).queryByText(/seção completa|Identificação|obrigatório/)).toBeNull();
    expect(campoNome()).toHaveFocus();
    expect(botaoSalvar()).toBeDisabled();
    await usuario.type(campoNome(), 'Beatriz Lima');
    expect(botaoSalvar()).toBeEnabled();
  });

  it('valida com as mensagens do backend ao sair do campo', async () => {
    servirClientes();
    const usuario = userEvent.setup();
    renderizar();
    await abrirNovo(usuario);

    await usuario.click(campoNome());
    await usuario.tab();
    expect(campoNome()).toHaveAccessibleDescription('Campo obrigatório.');
    await usuario.type(campoEmail(), 'maria@');
    await usuario.tab();

    expect(campoEmail()).toHaveAccessibleDescription(
      'E-mail inválido. Use o formato nome@dominio.com.',
    );
  });

  it('salva com a Idempotency-Key, fecha, mostra o toast e destaca o cliente novo na lista', async () => {
    const { envios } = servirClientes();
    const usuario = userEvent.setup();
    const { clienteDeConsultas } = renderizar();
    // A busca do seletor do pedido, em cache: o cadastro novo precisa aparecer nela.
    clienteDeConsultas.setQueryData(['clientes', 'busca', 'bea'], []);
    await abrirNovo(usuario);

    await usuario.type(campoNome(), '  Beatriz Lima ');
    await usuario.click(botaoSalvar());

    expect(await screen.findByText('Cliente criado')).toBeInTheDocument();
    expect(envios).toEqual([
      {
        metodo: 'POST',
        caminho: '/customers',
        corpo: { nome: 'Beatriz Lima', email: null },
        chave: expect.stringMatching(/^[0-9a-f-]{36}$/) as unknown as string,
      },
    ]);
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    const nova = await screen.findByRole('row', { name: /Beatriz Lima/ });
    expect(nova).toHaveAttribute('data-destacada', 'true');
    expect(clienteDeConsultas.getQueryState(['clientes', 'busca', 'bea'])?.isInvalidated).toBe(
      true,
    );
  });

  it('durante o envio mostra "Salvando…", não envia de novo e não fecha', async () => {
    const { envios } = servirClientes();
    servidor.use(
      rede.post('/api/customers', async ({ request }) => {
        envios.push({ metodo: 'POST', caminho: '', corpo: await request.json(), chave: null });
        await delay('infinite');
        return HttpResponse.json(NOVA, { status: 201 });
      }),
    );
    const usuario = userEvent.setup();
    renderizar();
    await abrirNovo(usuario);
    await usuario.type(campoNome(), 'Beatriz Lima');

    await usuario.click(botaoSalvar());

    const botao = await within(dialogo()).findByRole('button', { name: 'Salvando…' });
    expect(botao).toBeDisabled();
    expect(botao).toHaveAttribute('aria-busy', 'true');
    await usuario.click(botao);
    await usuario.keyboard('{Escape}');
    expect(envios).toHaveLength(1);
    expect(dialogo()).toBeInTheDocument();
  });

  it('o reenvio depois de erro de rede usa a mesma Idempotency-Key', async () => {
    const { envios } = servirClientes();
    servidor.use(
      rede.post(
        '/api/customers',
        async ({ request }) => {
          envios.push({
            metodo: 'POST',
            caminho: '/customers',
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
    await abrirNovo(usuario);
    await usuario.type(campoNome(), 'Beatriz Lima');

    await usuario.click(botaoSalvar());
    expect(await within(dialogo()).findByRole('alert')).toHaveTextContent(
      'Sem conexão com o servidor. Conferir a conexão e tentar novamente.',
    );
    await usuario.click(botaoSalvar());

    expect(await screen.findByText('Cliente criado')).toBeInTheDocument();
    expect(envios).toHaveLength(2);
    expect(envios[0]?.chave).toMatch(/^[0-9a-f-]{36}$/);
    expect(envios[1]?.chave).toBe(envios[0]?.chave);
  });

  it('erro de validação da API cai no campo pelo nome; outro erro, no alerta do topo', async () => {
    servirClientes();
    servidor.use(
      rede.post(
        '/api/customers',
        () =>
          HttpResponse.json(
            {
              title: 'Dados inválidos.',
              status: 400,
              errors: { email: ['E-mail inválido. Use o formato nome@dominio.com.'] },
            },
            { status: 400 },
          ),
        { once: true },
      ),
      rede.post(
        '/api/customers',
        () =>
          HttpResponse.json(
            {
              title: 'Idempotency-Key já usada em outra requisição. Gerar uma chave nova.',
              status: 422,
              codigo: 'idempotencia.chave_reutilizada',
            },
            { status: 422 },
          ),
        { once: true },
      ),
    );
    const usuario = userEvent.setup();
    renderizar();
    await abrirNovo(usuario);
    await usuario.type(campoNome(), 'Beatriz Lima');

    await usuario.click(botaoSalvar());
    await waitFor(() =>
      expect(campoEmail()).toHaveAccessibleDescription(
        'E-mail inválido. Use o formato nome@dominio.com.',
      ),
    );
    expect(campoEmail()).toHaveFocus();
    expect(within(dialogo()).queryByRole('alert')).not.toBeInTheDocument();

    await usuario.click(botaoSalvar());
    expect(await within(dialogo()).findByRole('alert')).toHaveTextContent(
      'Idempotency-Key já usada em outra requisição. Gerar uma chave nova.',
    );
  });

  it('fechar com dados pede confirmação dentro da página; sem dados, fecha direto', async () => {
    servirClientes();
    const usuario = userEvent.setup();
    renderizar();
    await abrirNovo(usuario);

    await usuario.type(campoNome(), 'Bea');
    await usuario.keyboard('{Escape}');
    const confirmacao = screen.getByRole('alertdialog', { name: 'Sair sem salvar o cliente?' });
    await usuario.click(within(confirmacao).getByRole('button', { name: 'Continuar editando' }));
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();
    expect(campoNome()).toHaveValue('Bea');

    await usuario.click(within(dialogo()).getByRole('button', { name: 'Cancelar' }));
    await usuario.click(screen.getByRole('button', { name: 'Descartar alterações' }));
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Novo cliente' })).toHaveFocus();

    await abrirNovo(usuario);
    await usuario.click(within(dialogo()).getByRole('button', { name: 'Fechar' }));
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();
  });
});

describe('alteração de cliente', () => {
  it('abre com os dados da linha e envia o PUT com o cadastro inteiro', async () => {
    const { envios } = servirClientes();
    const usuario = userEvent.setup();
    renderizar();

    const [editarMaria] = await screen.findAllByRole('button', { name: 'Editar Maria Souza' });
    await usuario.click(editarMaria as HTMLElement);
    expect(screen.getByRole('dialog', { name: 'Editar cliente' })).toBeInTheDocument();
    expect(campoNome()).toHaveValue('Maria Souza');
    expect(campoEmail()).toHaveValue('maria@exemplo.com');
    await usuario.clear(campoEmail());
    await usuario.click(botaoSalvar());

    expect(await screen.findByText('Cliente alterado')).toBeInTheDocument();
    expect(envios).toEqual([
      {
        metodo: 'PUT',
        caminho: `/customers/${MARIA.id}`,
        corpo: { nome: 'Maria Souza', email: null },
        chave: null,
      },
    ]);
    await waitFor(() => expect(within(linhas()[1] as HTMLElement).getByText('—')).toBeVisible());
  });
});

describe('exclusão de cliente', () => {
  async function pedirExclusao(usuario: UserEvent, nome: string) {
    await usuario.click(await screen.findByRole('button', { name: `Excluir ${nome}` }));
    return screen.getByRole('alertdialog', { name: `Excluir cliente ${nome}?` });
  }

  it('confirmada, exclui, mostra o toast e a lista se atualiza', async () => {
    const { envios } = servirClientes();
    const usuario = userEvent.setup();
    renderizar();

    const confirmacao = await pedirExclusao(usuario, 'Ana Reis');
    expect(within(confirmacao).getByRole('button', { name: 'Cancelar' })).toHaveFocus();
    await usuario.click(within(confirmacao).getByRole('button', { name: 'Excluir cliente' }));

    expect(await screen.findByText('Cliente excluído')).toBeInTheDocument();
    expect(envios).toEqual([
      { metodo: 'DELETE', caminho: `/customers/${ANA.id}`, corpo: null, chave: null },
    ]);
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();
    await waitFor(() => expect(screen.queryByText('Ana Reis')).not.toBeInTheDocument());
    expect(screen.getByText('2 clientes')).toBeInTheDocument();
  });

  it('cliente com pedido: o 409 aparece no diálogo, que continua aberto', async () => {
    servirClientes({ comPedido: [ANA.id] });
    const usuario = userEvent.setup();
    renderizar();

    const confirmacao = await pedirExclusao(usuario, 'Ana Reis');
    await usuario.click(within(confirmacao).getByRole('button', { name: 'Excluir cliente' }));

    expect(await within(confirmacao).findByRole('alert')).toHaveTextContent(
      'Cliente com pedidos não pode ser excluído.',
    );
    expect(screen.getByRole('alertdialog')).toBeInTheDocument();
    expect(screen.getByText('Ana Reis')).toBeInTheDocument();
  });

  it('cliente que já não existe: fecha, o toast diz o que houve e a lista se atualiza', async () => {
    const { banco } = servirClientes();
    const usuario = userEvent.setup();
    renderizar();

    const confirmacao = await pedirExclusao(usuario, 'Ana Reis');
    banco.splice(0, 1);
    await usuario.click(within(confirmacao).getByRole('button', { name: 'Excluir cliente' }));

    expect(await screen.findByText('Cliente não encontrado.')).toBeInTheDocument();
    expect(screen.getByText('A lista foi atualizada.')).toBeInTheDocument();
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();
    await waitFor(() => expect(screen.getByText('2 clientes')).toBeInTheDocument());
  });
});
