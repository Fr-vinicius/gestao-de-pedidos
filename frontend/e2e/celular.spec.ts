import { test } from '@playwright/test';

import { cadastrarPelaApi, criarPedidoEAcompanhar, entrar, novaConta } from './apoio';

// O cadastro pela tela é coberto na jornada do desktop: aqui a conta nasce pela API.
test('no celular, o pedido criado chega a Finalizado com aviso e histórico', async ({
  page,
  request,
}) => {
  const conta = novaConta();
  await cadastrarPelaApi(request, conta);
  await entrar(page, conta);
  await criarPedidoEAcompanhar(page);
});
