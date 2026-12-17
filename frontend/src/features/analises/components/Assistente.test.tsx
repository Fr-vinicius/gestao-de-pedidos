import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http as rede, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';

import { renderizarRotas } from '@/shared/testes/renderizar';
import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { Assistente } from './Assistente';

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

const SUGESTOES = [
  'Quantos pedidos temos hoje?',
  'Qual o tempo médio para aprovar os pedidos?',
  'Quantos pedidos estão pendentes?',
  'Qual o valor total de pedidos finalizados este mês?',
];

/**
 * O módulo ligado e a rota de perguntas respondendo como cada teste pede. Guarda as perguntas recebidas
 * e quantas vezes o status foi consultado. Nenhum teste chama o provedor de verdade.
 */
function servirPerguntas(
  responder: () => Response | Promise<Response> = () => HttpResponse.json(RESPOSTA),
  ativo = true,
) {
  const chamadas = { perguntas: [] as unknown[], status: 0 };
  servidor.use(
    rede.get('/api/analytics/ask/status', () => {
      chamadas.status += 1;
      return HttpResponse.json({ ativo });
    }),
    rede.post('/api/analytics/ask', async ({ request }) => {
      chamadas.perguntas.push(await request.json());
      return responder();
    }),
  );
  return chamadas;
}

function problema(
  status: number,
  title: string,
  codigo?: string,
  headers?: Record<string, string>,
) {
  return HttpResponse.json({ title, status, codigo }, { status, headers });
}

/** Uma resposta que só chega quando o teste mandar, para ver o "pensando". */
function respostaPendente() {
  let liberar: () => void = () => {};
  const pronta = new Promise<void>((resolver) => {
    liberar = resolver;
  });
  return {
    liberar: () => liberar(),
    responder: async () => {
      await pronta;
      return HttpResponse.json(RESPOSTA);
    },
  };
}

async function abrir() {
  const usuario = userEvent.setup();
  renderizarRotas([{ path: '/', element: <Assistente /> }], '/');
  await usuario.click(screen.getByRole('button', { name: 'Abrir assistente' }));
  const painel = screen.getByRole('dialog', { name: 'Assistente' });
  return { usuario, painel };
}

describe('Assistente', () => {
  it('fechado, é só o botão e não consulta a API', () => {
    const chamadas = servirPerguntas();
    renderizarRotas([{ path: '/', element: <Assistente /> }], '/');

    expect(screen.getByRole('button', { name: 'Abrir assistente' })).toBeInTheDocument();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(chamadas.status).toBe(0);
  });

  it('abre com a saudação, as sugestões e o foco no campo, e fecha devolvendo o foco ao botão', async () => {
    const chamadas = servirPerguntas();
    const { usuario, painel } = await abrir();

    expect(screen.queryByRole('button', { name: 'Abrir assistente' })).not.toBeInTheDocument();
    expect(within(painel).getByRole('textbox', { name: 'Pergunta' })).toHaveFocus();
    expect(within(painel).getByRole('textbox', { name: 'Pergunta' })).toHaveAttribute(
      'maxlength',
      '300',
    );
    expect(
      within(painel).getByText(
        'Perguntas sobre os pedidos desta conta, respondidas com os dados dela.',
      ),
    ).toBeInTheDocument();
    const sugestoes = within(within(painel).getByRole('list', { name: 'Sugestões' })).getAllByRole(
      'button',
    );
    expect(sugestoes.map((sugestao) => sugestao.textContent)).toEqual(SUGESTOES);
    expect(within(painel).getByRole('button', { name: 'Enviar pergunta' })).toBeDisabled();
    await waitFor(() => expect(chamadas.status).toBe(1));

    await usuario.click(within(painel).getByRole('button', { name: 'Fechar assistente' }));

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Abrir assistente' })).toHaveFocus();
  });

  it('Esc fecha o painel', async () => {
    servirPerguntas();
    const { usuario } = await abrir();

    await usuario.keyboard('{Escape}');

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Abrir assistente' })).toHaveFocus();
  });

  it('a sugestão envia a pergunta; os pontos aparecem e somem com a resposta, que traz números e consultas', async () => {
    const pendente = respostaPendente();
    const chamadas = servirPerguntas(pendente.responder);
    const { usuario, painel } = await abrir();
    const conversa = within(painel).getByRole('log', { name: 'Conversa' });

    await usuario.click(
      within(painel).getByRole('button', { name: 'Quantos pedidos temos hoje?' }),
    );

    expect(conversa).toHaveAttribute('aria-live', 'polite');
    expect(within(conversa).getByText('Quantos pedidos temos hoje?')).toBeInTheDocument();
    expect(within(painel).queryByRole('list', { name: 'Sugestões' })).not.toBeInTheDocument();
    expect(await within(conversa).findByText('Consultando os pedidos…')).toBeInTheDocument();
    await waitFor(() =>
      expect(chamadas.perguntas).toEqual([{ pergunta: 'Quantos pedidos temos hoje?' }]),
    );

    pendente.liberar();

    const texto = await within(conversa).findByText(/Hoje foram criados/);
    expect(within(conversa).queryByText('Consultando os pedidos…')).not.toBeInTheDocument();
    expect(texto).toHaveTextContent('Hoje foram criados 12 pedidos, somando R$ 2.874,30.');
    expect(Array.from(texto.querySelectorAll('strong'), (numero) => numero.textContent)).toEqual([
      '12',
      'R$ 2.874,30',
    ]);
    const resumo = within(conversa).getByText('Consultas: Contagem de pedidos, Soma do valor');
    expect(resumo.closest('details')).not.toHaveAttribute('open');

    await usuario.click(resumo);

    expect(within(conversa).getAllByText('periodo: hoje')).toHaveLength(2);
    expect(within(conversa).getByText(/"total_formatado": "R\$ 2\.874,30"/)).toBeVisible();
  });

  it('digitar e teclar Enter envia e limpa o campo; Shift+Enter só quebra a linha', async () => {
    const chamadas = servirPerguntas();
    const { usuario, painel } = await abrir();
    const campo = within(painel).getByRole('textbox', { name: 'Pergunta' });

    await usuario.type(campo, 'Quantos pedidos{Shift>}{Enter}{/Shift}estão pendentes?');
    expect(campo).toHaveValue('Quantos pedidos\nestão pendentes?');
    expect(chamadas.perguntas).toHaveLength(0);

    await usuario.keyboard('{Enter}');

    expect(await within(painel).findByText(/Hoje foram criados/)).toBeInTheDocument();
    expect(chamadas.perguntas).toEqual([{ pergunta: 'Quantos pedidos\nestão pendentes?' }]);
    expect(campo).toHaveValue('');
    expect(campo).toHaveFocus();
  });

  it('enquanto pensa, nada mais é enviado', async () => {
    const pendente = respostaPendente();
    const chamadas = servirPerguntas(pendente.responder);
    const { usuario, painel } = await abrir();
    const campo = within(painel).getByRole('textbox', { name: 'Pergunta' });

    await usuario.type(campo, 'Quantos pedidos temos hoje?{Enter}');
    await within(painel).findByText('Consultando os pedidos…');
    await usuario.type(campo, 'Outra pergunta{Enter}');

    expect(campo).toHaveValue('Outra pergunta');
    expect(within(painel).getByRole('button', { name: 'Enviar pergunta' })).toBeDisabled();
    pendente.liberar();
    await within(painel).findByText(/Hoje foram criados/);
    expect(chamadas.perguntas).toHaveLength(1);
  });

  it('a conversa continua ao fechar e abrir o painel', async () => {
    servirPerguntas();
    const { usuario, painel } = await abrir();
    await usuario.click(
      within(painel).getByRole('button', { name: 'Quantos pedidos temos hoje?' }),
    );
    await within(painel).findByText(/Hoje foram criados/);

    await usuario.click(within(painel).getByRole('button', { name: 'Fechar assistente' }));
    await usuario.click(screen.getByRole('button', { name: 'Abrir assistente' }));

    const reaberto = screen.getByRole('dialog', { name: 'Assistente' });
    expect(within(reaberto).getByText('Quantos pedidos temos hoje?')).toBeInTheDocument();
    expect(within(reaberto).getByText(/Hoje foram criados/)).toBeInTheDocument();
  });

  it('com o módulo desligado no status, mostra o aviso e trava o campo e as sugestões', async () => {
    const chamadas = servirPerguntas(undefined, false);
    const { painel } = await abrir();

    expect(await within(painel).findByRole('status')).toHaveTextContent(
      'Módulo de perguntas desativado. Configurar a chave do provedor no .env.',
    );
    expect(within(painel).getByRole('textbox', { name: 'Pergunta' })).toBeDisabled();
    expect(within(painel).getByRole('button', { name: 'Enviar pergunta' })).toBeDisabled();
    for (const sugestao of SUGESTOES) {
      expect(within(painel).getByRole('button', { name: sugestao })).toBeDisabled();
    }
    expect(chamadas.perguntas).toHaveLength(0);
  });

  it('o 503 de módulo desligado numa pergunta trava a conversa, sem balão de erro', async () => {
    servirPerguntas(() =>
      problema(
        503,
        'Módulo de perguntas desativado. Configurar a chave do provedor no .env.',
        'perguntas.desativado',
      ),
    );
    const { usuario, painel } = await abrir();

    await usuario.type(
      within(painel).getByRole('textbox', { name: 'Pergunta' }),
      'Quantos pedidos temos hoje?{Enter}',
    );

    expect(await within(painel).findByRole('status')).toHaveTextContent(
      'Módulo de perguntas desativado. Configurar a chave do provedor no .env.',
    );
    expect(within(painel).getByRole('textbox', { name: 'Pergunta' })).toBeDisabled();
    expect(within(painel).getAllByText(/Módulo de perguntas desativado/)).toHaveLength(1);
  });

  it('o erro da API vira um balão com a mensagem, e a pergunta pode ser feita de novo', async () => {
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
    const { usuario, painel } = await abrir();
    const campo = within(painel).getByRole('textbox', { name: 'Pergunta' });

    await usuario.type(campo, 'Quantos pedidos temos hoje?{Enter}');
    expect(
      await within(painel).findByText(
        'Provedor de IA indisponível. Tentar novamente em instantes.',
      ),
    ).toBeInTheDocument();
    expect(campo).toBeEnabled();

    falhar = false;
    await usuario.type(campo, 'Quantos pedidos temos hoje?{Enter}');

    expect(await within(painel).findByText(/Hoje foram criados/)).toBeInTheDocument();
  });

  it('acima do limite de perguntas, o balão diz quanto esperar', async () => {
    servirPerguntas(() =>
      problema(429, 'Muitas requisições. Aguardar antes de tentar novamente.', undefined, {
        'Retry-After': '42',
      }),
    );
    const { usuario, painel } = await abrir();

    await usuario.click(
      within(painel).getByRole('button', { name: 'Quantos pedidos temos hoje?' }),
    );

    expect(
      await within(painel).findByText(
        'Muitas requisições. Aguardar antes de tentar novamente. Tempo de espera: 42 segundos.',
      ),
    ).toBeInTheDocument();
  });
});
