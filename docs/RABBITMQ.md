# RabbitMQ: referência de integração para Gestão de Pedidos

Estrutura criada em 15/12/2026, a partir das decisões do projeto. Nada foi testado contra um broker
real ainda. **Antes do primeiro módulo que use o broker (fase `feat/mensageria-worker`), leia a
documentação oficial do RabbitMQ e do cliente .NET na versão instalada** e complete as seções
abaixo. A API do `RabbitMQ.Client` mudou bastante entre as versões 6 e 7 (tudo assíncrono), então não
escreva de memória.

- O que está marcado como **documentação** vem das páginas oficiais.
- **visto na prática em dd/mm/aaaa**: testado por nós, com a versão usada e o resultado.
- Onde a documentação não diz, está escrito **não documentado**. Inferência é marcada como tal.

Fontes: <https://www.rabbitmq.com/docs> e <https://www.rabbitmq.com/client-libraries/dotnet-api-guide>.

## 1. Conceitos

Exchange, fila, binding, routing key, ack manual, publisher confirm, prefetch, dead-letter exchange,
TTL de fila, fila quorum. A completar com o que a leitura confirmar.

## 2. Conexão e limites

- Imagem do compose: `rabbitmq:4-management-alpine`. Painel em `http://localhost:15672`.
- Usuário e senha por `RABBITMQ_USER` e `RABBITMQ_PASSWORD`.
- Uma conexão por processo e um canal por consumidor ou publicador. Canal não é compartilhado
  entre threads (inferência a confirmar na documentação da versão).

## 3. Operações deste projeto

Topologia declarada pela própria aplicação na subida, de forma idempotente:

| peça | tipo | detalhe |
|---|---|---|
| `pedidos` | exchange topic, durável | recebe todos os eventos de pedido |
| `pedidos.processamento` | fila quorum, durável | ligada a `pedido.criado`, consumida pelo worker |
| `pedidos.processamento.retry.5s`, `.15s`, `.45s` | filas duráveis com TTL | devolvem a mensagem para a fila principal depois do tempo |
| `pedidos.dlx` | exchange de dead-letter | |
| `pedidos.processamento.dlq` | fila durável | mensagens que passaram de 3 tentativas |
| fila por instância da API | exclusiva e temporária | ligada a `pedido.status_alterado`, alimenta o SSE |

- Publicação: mensagem persistente, com publisher confirm. A linha do outbox só é marcada como
  enviada depois da confirmação do broker.
- Consumo: ack manual, prefetch de 10 e concorrência de 10 no consumidor.
- O contrato das mensagens está em `docs/API.md` ("Mensagens na fila").

## 4. Erros e reentrega

- Sem ack (worker caiu), o broker entrega de novo. O consumidor é idempotente.
- Erro tratado: o worker republica a mensagem na fila de retry da vez, com o header `tentativas`
  somado, e confirma a original. Depois de 3 tentativas, publica na DLQ.
- A confirmar na prática: comportamento do limite de entregas das filas quorum (`x-delivery-limit`)
  e como ele convive com o retry por republicação.

## 5. Decisões para este projeto

| decisão | motivo |
|---|---|
| `RabbitMQ.Client` direto, sem MassTransit | a MassTransit 9 tem licença comercial, e o código direto deixa a confiabilidade explícita |
| Retry por filas com TTL, e não por plugin de mensagem atrasada | funciona na imagem oficial, sem plugin |
| Três filas de retry (5 s, 15 s, 45 s) | TTL por fila evita o bloqueio de cabeça de fila que o TTL por mensagem causa |
| Eventos de status também saem pelo outbox | a transição e o evento ficam na mesma transação |

## 6. O que validar na prática

- [ ] Declaração idempotente da topologia em subida repetida.
- [ ] Publisher confirm: o que acontece quando o broker cai entre publicar e confirmar.
- [ ] Reentrega depois de matar o worker durante a espera de 5 segundos.
- [ ] Caminho completo de retry até a DLQ, com os três tempos.
- [ ] Health check da API e do worker quando o broker cai e quando volta.
- [ ] Fila exclusiva da API some quando a instância cai e é recriada na volta.
