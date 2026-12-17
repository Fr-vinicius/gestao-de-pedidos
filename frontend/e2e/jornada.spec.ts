import { expect, test } from '@playwright/test';

import {
  cadastrarPelaApi,
  cadastrarPelaTela,
  criarPedidoEAcompanhar,
  entrar,
  novaConta,
} from './apoio';

// Um teste só, em passos: cada passo depende da conta e do pedido do anterior.
test('conta nova entra, cria pedido, vê o Finalizado, e outra conta não vê o pedido', async ({
  page,
  browser,
  request,
}, testInfo) => {
  const conta = novaConta();

  await test.step('cadastrar conta nova e entrar no sistema', async () => {
    await page.goto('/cadastro');
    await expect(page.getByRole('heading', { level: 1, name: 'Criar conta' })).toBeVisible();
    await cadastrarPelaTela(page, conta);
    await expect(page).toHaveURL(/\/pedidos$/);
    await expect(page.getByRole('heading', { level: 1, name: 'Pedidos' })).toBeVisible();
    await expect(page.getByText(conta.nomeDaConta, { exact: true })).toBeVisible();
    await expect(page.getByText(conta.email, { exact: true })).toBeVisible();
    await expect(page.getByText('Nenhum pedido ainda.')).toBeVisible();
  });

  await test.step('sair e entrar de novo', async () => {
    await page.getByRole('button', { name: 'Sair' }).click();
    await expect(page).toHaveURL(/\/entrar$/);
    await expect(page.getByRole('heading', { level: 1, name: 'Entrar' })).toBeVisible();
    await entrar(page, conta);
    await expect(page.getByText(conta.nomeDaConta, { exact: true })).toBeVisible();
    await expect(page.getByText(conta.email, { exact: true })).toBeVisible();
  });

  const pedido = await criarPedidoEAcompanhar(page);

  await test.step('segunda conta não vê o pedido da primeira', async () => {
    const outraConta = novaConta();
    await cadastrarPelaApi(request, outraConta);
    // Outro contexto do navegador: as duas sessões ficam abertas ao mesmo tempo, sem cookie em comum.
    const contexto = await browser.newContext({
      baseURL: testInfo.project.use.baseURL,
      viewport: testInfo.project.use.viewport,
      locale: testInfo.project.use.locale,
      timezoneId: testInfo.project.use.timezoneId,
    });
    try {
      const outraPagina = await contexto.newPage();
      await entrar(outraPagina, outraConta);
      await expect(outraPagina.getByText('Nenhum pedido ainda.')).toBeVisible();
      await expect(outraPagina.getByText(pedido.numero)).toHaveCount(0);

      await outraPagina.goto(`/pedidos/${pedido.id}`);
      const painel = outraPagina.getByRole('dialog');
      await expect(painel.getByRole('alert')).toHaveText('Pedido não encontrado.');
      await expect(painel.getByRole('button', { name: 'Tentar novamente' })).toHaveCount(0);
      await expect(painel).not.toContainText(pedido.cliente);
    } finally {
      await contexto.close();
    }
  });
});
