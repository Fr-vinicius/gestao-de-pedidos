import { randomUUID } from 'node:crypto';

import { type APIRequestContext, expect, type Page, test } from '@playwright/test';

export interface Conta {
  nomeDaConta: string;
  nome: string;
  email: string;
  senha: string;
}

export interface PedidoCriado {
  id: string;
  /** O número curto que a tela mostra, como "#A1B2C3". */
  numero: string;
  cliente: string;
}

/** Uma conta nova a cada chamada: e-mail único e senha gerada na hora, nada fixo no código. */
export function novaConta(): Conta {
  const sufixo = randomUUID().slice(0, 8);
  return {
    nomeDaConta: `Loja E2E ${sufixo}`,
    nome: `Pessoa E2E ${sufixo}`,
    email: `e2e-${sufixo}@pedidos.test`,
    senha: randomUUID(),
  };
}

const TENTATIVAS_DE_CADASTRO = 3;

/**
 * O cadastro tem limite de 3 por minuto por IP, e a suíte rodada de novo dentro do mesmo minuto
 * esbarra nele. A espera é a que a API informa no Retry-After do 429: o limite fica como está.
 */
async function esperarOQueAApiPediu(cabecalhos: Record<string, string>): Promise<void> {
  const segundos = Number(cabecalhos['retry-after']);
  if (!Number.isFinite(segundos) || segundos <= 0) {
    throw new Error('A API respondeu 429 sem Retry-After.');
  }
  await new Promise((resolver) => setTimeout(resolver, segundos * 1000));
}

/** Cria a conta pela API, para os testes cujo assunto não é a tela de cadastro. */
export async function cadastrarPelaApi(request: APIRequestContext, conta: Conta): Promise<void> {
  for (let tentativa = 1; ; tentativa++) {
    const resposta = await request.post('/api/auth/register', {
      data: {
        nome_da_conta: conta.nomeDaConta,
        nome: conta.nome,
        email: conta.email,
        senha: conta.senha,
      },
    });
    if (resposta.status() !== 429 || tentativa === TENTATIVAS_DE_CADASTRO) {
      expect(resposta.status(), 'cadastro da conta pela API').toBe(201);
      return;
    }
    await esperarOQueAApiPediu(resposta.headers());
  }
}

/** Preenche a tela de cadastro e envia, esperando a vaga do limite se a API pedir. */
export async function cadastrarPelaTela(page: Page, conta: Conta): Promise<void> {
  await page.getByLabel('Nome da conta', { exact: true }).fill(conta.nomeDaConta);
  await page.getByLabel('Nome', { exact: true }).fill(conta.nome);
  await page.getByLabel('E-mail', { exact: true }).fill(conta.email);
  await page.getByLabel('Senha', { exact: true }).fill(conta.senha);

  for (let tentativa = 1; ; tentativa++) {
    const [resposta] = await Promise.all([
      page.waitForResponse(
        (r) => r.url().endsWith('/api/auth/register') && r.request().method() === 'POST',
      ),
      page.getByRole('button', { name: 'Criar conta' }).click(),
    ]);
    if (resposta.status() !== 429 || tentativa === TENTATIVAS_DE_CADASTRO) {
      expect(resposta.status(), 'cadastro da conta pela tela').toBe(201);
      return;
    }
    await esperarOQueAApiPediu(resposta.headers());
  }
}

export async function entrar(page: Page, conta: Conta): Promise<void> {
  await page.goto('/entrar');
  await page.getByLabel('E-mail', { exact: true }).fill(conta.email);
  await page.getByLabel('Senha', { exact: true }).fill(conta.senha);
  await page.getByRole('button', { name: 'Entrar', exact: true }).click();
  await expect(page.getByRole('heading', { level: 1, name: 'Pedidos' })).toBeVisible();
}

/** O Processando chega em até 1 s e o Finalizado 5 s depois dele; a folga cobre um worker ocupado. */
const ATE_FINALIZAR_MS = 20_000;

/**
 * O fluxo principal do enunciado na tela: criar o pedido com cliente e produto digitados, vê-lo na
 * lista antes de terminar, receber o aviso de Finalizado sem recarregar e conferir o histórico.
 */
export async function criarPedidoEAcompanhar(page: Page): Promise<PedidoCriado> {
  const sufixo = randomUUID().slice(0, 8);
  const cliente = `Cliente E2E ${sufixo}`;
  const produto = `Produto E2E ${sufixo}`;

  const pedido = await test.step('criar pedido com cliente e produto digitados', async () => {
    await page.getByRole('button', { name: 'Novo pedido' }).click();
    await expect(page.getByRole('heading', { level: 1, name: 'Novo pedido' })).toBeVisible();
    await page.getByRole('combobox', { name: 'Cliente' }).fill(cliente);
    await page.getByRole('combobox', { name: 'Produto' }).fill(produto);
    const valor = page.getByRole('textbox', { name: 'Valor' });
    await valor.fill('24990');
    await expect(valor).toHaveValue('249,90');
    await page.getByRole('button', { name: 'Criar pedido' }).click();

    await expect(page.getByRole('status').filter({ hasText: 'Pedido criado' })).toBeVisible();
    await expect(page).toHaveURL(/\/pedidos\/[0-9a-f-]{36}$/);
    const id = new URL(page.url()).pathname.split('/').at(-1) ?? '';
    const titulo = page.getByRole('dialog').getByRole('heading', { name: /^Pedido #[0-9A-F]{6}$/ });
    const numero = ((await titulo.textContent()) ?? '').replace('Pedido ', '');
    return { id, numero, cliente };
  });

  const linha = page.getByRole('row').filter({ hasText: pedido.numero });

  await test.step('ver o pedido na lista antes de terminar', async () => {
    // Uma marca na página: se ela recarregar daqui até o Finalizado, a marca some.
    await page.evaluate(() => {
      (globalThis as { marcaDoE2e?: boolean }).marcaDoE2e = true;
    });
    await page.getByRole('dialog').getByRole('button', { name: 'Fechar' }).click();
    await expect(page.getByRole('dialog')).toHaveCount(0);
    await expect(linha).toContainText(cliente);
    // O publicador leva até 1 s para tirar o pedido de Pendente: a linha pode já estar em
    // Processando. O histórico, no fim, confirma que ele passou por Pendente.
    await expect(linha).toContainText(/Pendente|Processando/);
    await expect(linha).not.toContainText('Finalizado');
  });

  await test.step('receber o aviso de Finalizado sem recarregar', async () => {
    await expect(
      page.getByRole('status').filter({ hasText: `Pedido ${pedido.numero} · Finalizado` }),
    ).toBeVisible({ timeout: ATE_FINALIZAR_MS });
    await expect(linha).toContainText('Finalizado');
    const semRecarregar = await page.evaluate(
      () => (globalThis as { marcaDoE2e?: boolean }).marcaDoE2e === true,
    );
    expect(semRecarregar, 'a página não recarregou').toBe(true);
  });

  await test.step('abrir o detalhe e ver o histórico de status', async () => {
    await linha.getByRole('link', { name: pedido.numero }).click();
    const painel = page.getByRole('dialog');
    await expect(painel.getByRole('heading', { name: `Pedido ${pedido.numero}` })).toBeVisible();
    await expect(painel).toContainText(cliente);
    await expect(painel).toContainText(produto);
    await expect(painel).toContainText('R$ 249,90');
    await expect(
      painel.getByRole('region', { name: 'Histórico de status' }).getByRole('listitem'),
    ).toHaveText([/Pendente/, /Processando/, /Finalizado/]);
  });

  return pedido;
}
