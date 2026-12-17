import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { delay, http as rede, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';

import { renderizarRotas } from '@/shared/testes/renderizar';
import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { PaginaDePerguntas } from './PaginaDePerguntas';

usarServidorDeTeste();

const RESPOSTA = {
  resposta: 'Hoje foram criados 12 pedidos, somando R$ 2.874,30.',
  consultas: [
    {
      ferramenta: 'contar_pedidos',
      argumentos: { periodo: 'hoje' },
      resultado: { quantidade: 12 },
    },
    {
      ferramenta: 'somar_valor_pedidos',
      argumentos: { periodo: 'hoje' },
      resultado: { total: 2874.3, total_formatado: 'R$ 2.874,30' },
    },
  ],
};

/**
 * O módulo ligado e a rota de perguntas respondendo sempre o mesmo, com as perguntas recebidas
 * guardadas. O status ligado vale para o teste que chama de novo com o status desligado.
 */
function servirPerguntas(
  responder: () => Response | Promise<Response> = () => HttpResponse.json(RESPOSTA),
) {
  const perguntas: unknown[] = [];
  servidor.use(
    rede.get('/api/analytics/ask/status', () => HttpResponse.json({ ativo: true })),
    rede.post('/api/analytics/ask', async ({ request }) => {
      perguntas.push(await request.json());
      return responder();
    }),
  );
  return perguntas;
}

function problema(
  status: number,
  title: string,
  codigo?: string,
  headers?: Record<string, string>,
) {
  return HttpResponse.json({ title, status, codigo }, { status, headers });
}

function renderizar() {
  return renderizarRotas([{ path: '/perguntas', element: <PaginaDePerguntas /> }], '/perguntas');
}

describe('PaginaDePerguntas', () => {
  it('mostra o título sozinho, o campo e os quatro exemplos do enunciado', () => {
    servirPerguntas();
    renderizar();

    expect(screen.getByRole('heading', { level: 1, name: 'Perguntas' })).toBeInTheDocument();
    expect(screen.getByRole('textbox', { name: 'Pergunta' })).toHaveAttribute('maxlength', '300');
    const exemplos = within(screen.getByRole('group', { name: 'Exemplos' })).getAllByRole('button');
    expect(exemplos.map((exemplo) => exemplo.textContent)).toEqual([
      'Quantos pedidos temos hoje?',
      'Qual o tempo médio para aprovar os pedidos?',
      'Quantos pedidos estão pendentes?',
      'Qual o valor total de pedidos finalizados este mês?',
    ]);
  });

  it('clicar num exemplo pergunta e mostra a resposta com os números destacados', async () => {
    const usuario = userEvent.setup();
    const perguntas = servirPerguntas();
    renderizar();

    await usuario.click(screen.getByRole('button', { name: 'Quantos pedidos temos hoje?' }));

    const resposta = await screen.findByRole('region', { name: 'Resposta' });
    expect(perguntas).toEqual([{ pergunta: 'Quantos pedidos temos hoje?' }]);
    expect(screen.getByRole('textbox', { name: 'Pergunta' })).toHaveValue(
      'Quantos pedidos temos hoje?',
    );
    expect(resposta).toHaveTextContent('Hoje foram criados 12 pedidos, somando R$ 2.874,30.');
    expect(Array.from(resposta.querySelectorAll('strong'), (numero) => numero.textContent)).toEqual(
      ['12', 'R$ 2.874,30'],
    );
  });

  it('as consultas usadas ficam recolhidas e abrem para conferir argumentos e resultados', async () => {
    const usuario = userEvent.setup();
    servirPerguntas();
    renderizar();

    await usuario.click(screen.getByRole('button', { name: 'Quantos pedidos temos hoje?' }));
    const resumo = await screen.findByText('Consultas usadas (2)');
    const detalhes = resumo.closest('details');
    expect(detalhes).not.toHaveAttribute('open');

    await usuario.click(resumo);

    expect(detalhes).toHaveAttribute('open');
    expect(screen.getByText('Contagem de pedidos')).toBeVisible();
    expect(screen.getByText('Soma do valor')).toBeVisible();
    expect(screen.getAllByText('periodo: hoje')).toHaveLength(2);
    expect(screen.getByText(/"total_formatado": "R\$ 2\.874,30"/)).toBeVisible();
  });

  it('enviando, o botão mostra o gerúndio e nada mais é enviado', async () => {
    const usuario = userEvent.setup();
    const perguntas = servirPerguntas(async () => {
      await delay('infinite');
      return HttpResponse.json(RESPOSTA);
    });
    renderizar();

    await usuario.type(
      screen.getByRole('textbox', { name: 'Pergunta' }),
      'Quantos pedidos estão pendentes?',
    );
    await usuario.keyboard('{Enter}');

    const botao = await screen.findByRole('button', { name: 'Consultando…' });
    expect(botao).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Quantos pedidos temos hoje?' })).toBeDisabled();
    expect(screen.getByRole('region', { name: 'Consultando os pedidos' })).toBeInTheDocument();
    await usuario.click(botao);
    expect(perguntas).toHaveLength(1);
  });

  it('pergunta vazia não é enviada e mostra o erro no campo', async () => {
    const usuario = userEvent.setup();
    const perguntas = servirPerguntas();
    renderizar();

    await usuario.click(screen.getByRole('button', { name: 'Enviar pergunta' }));

    expect(await screen.findByText('Campo obrigatório.')).toBeInTheDocument();
    expect(screen.getByRole('textbox', { name: 'Pergunta' })).toHaveAttribute(
      'aria-invalid',
      'true',
    );
    expect(perguntas).toHaveLength(0);
  });

  it('sem a chave do provedor, mostra o painel desativado com a explicação da API e trava o campo', async () => {
    const usuario = userEvent.setup();
    servirPerguntas(() =>
      problema(
        503,
        'Módulo de perguntas desativado. Configurar a chave do provedor no .env.',
        'perguntas.desativado',
      ),
    );
    renderizar();

    await usuario.click(screen.getByRole('button', { name: 'Quantos pedidos temos hoje?' }));

    expect(await screen.findByRole('status')).toHaveTextContent(
      'Módulo de perguntas desativado. Configurar a chave do provedor no .env.',
    );
    expect(screen.getByRole('textbox', { name: 'Pergunta' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Enviar pergunta' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Quantos pedidos estão pendentes?' })).toBeDisabled();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('com o módulo desligado no status, abre com o painel desativado sem esperar a primeira pergunta', async () => {
    const perguntas = servirPerguntas();
    servidor.use(rede.get('/api/analytics/ask/status', () => HttpResponse.json({ ativo: false })));
    renderizar();

    expect(await screen.findByRole('status')).toHaveTextContent(
      'Módulo de perguntas desativado. Configurar a chave do provedor no .env.',
    );
    expect(screen.getByRole('textbox', { name: 'Pergunta' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Enviar pergunta' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Quantos pedidos temos hoje?' })).toBeDisabled();
    expect(perguntas).toHaveLength(0);
  });

  it('com o módulo ligado no status, o campo e os exemplos ficam liberados', async () => {
    let consultado = false;
    servirPerguntas();
    servidor.use(
      rede.get('/api/analytics/ask/status', () => {
        consultado = true;
        return HttpResponse.json({ ativo: true });
      }),
    );
    renderizar();

    await waitFor(() => expect(consultado).toBe(true));
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
    expect(screen.getByRole('textbox', { name: 'Pergunta' })).toBeEnabled();
    expect(screen.getByRole('button', { name: 'Quantos pedidos temos hoje?' })).toBeEnabled();
  });

  it('provedor fora do ar mostra o erro da API e deixa perguntar de novo', async () => {
    const usuario = userEvent.setup();
    let falhar = true;
    servirPerguntas(() =>
      falhar
        ? problema(
            503,
            'Provedor de IA indisponível. Tentar novamente em instantes.',
            'perguntas.provedor_indisponivel',
          )
        : HttpResponse.json(RESPOSTA),
    );
    renderizar();

    await usuario.click(screen.getByRole('button', { name: 'Quantos pedidos temos hoje?' }));
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Provedor de IA indisponível. Tentar novamente em instantes.',
    );

    falhar = false;
    await usuario.click(screen.getByRole('button', { name: 'Enviar pergunta' }));

    await waitFor(() => expect(screen.queryByRole('alert')).not.toBeInTheDocument());
    expect(screen.getByRole('region', { name: 'Resposta' })).toBeInTheDocument();
  });

  it('acima do limite de perguntas, diz quanto esperar', async () => {
    const usuario = userEvent.setup();
    servirPerguntas(() =>
      problema(429, 'Muitas requisições. Aguardar antes de tentar novamente.', undefined, {
        'Retry-After': '42',
      }),
    );
    renderizar();

    await usuario.click(screen.getByRole('button', { name: 'Quantos pedidos temos hoje?' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Muitas requisições. Aguardar antes de tentar novamente. Tempo de espera: 42 segundos.',
    );
  });
});
