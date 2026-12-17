# RabbitMQ: referência de integração para Gestão de Pedidos

Estrutura criada em 15/12/2026, a partir das decisões do projeto, e completada em 16/12/2026 com as
fases `feat/mensageria-worker` e `feat/tempo-real`, contra o broker `rabbitmq:4-management-alpine` (4.4.2) e o cliente
`RabbitMQ.Client` 7.3.1.

- O que está marcado como **documentação** vem das páginas oficiais ou da documentação XML do pacote.
- **visto na prática em 16/12/2026**: testado por nós, com as versões acima, nos testes de integração
  (Testcontainers) ou no compose.
- Onde a documentação não diz, está escrito **não documentado**. Inferência é marcada como tal.

Fontes: <https://www.rabbitmq.com/docs>, <https://www.rabbitmq.com/client-libraries/dotnet-api-guide>
e <https://www.rabbitmq.com/docs/quorum-queues>.

## 1. Conceitos

- **Exchange** recebe a publicação e a encaminha para as filas ligadas a ela (**binding**), pela
  **routing key**. `pedidos` é topic: a ligação `pedido.criado` recebe só os pedidos criados.
- **Ack manual**: a mensagem entregue fica "sem confirmação" até o consumidor confirmar. Se o canal
  fechar antes, o broker a devolve para a fila.
- **Publisher confirm**: o broker confirma cada mensagem publicada depois de aceitá-la em todas as
  filas para onde ela foi roteada. Sem a confirmação, a publicação não está garantida.
- **Prefetch**: quantas mensagens sem confirmação o broker entrega de uma vez a um consumidor.
- **TTL de fila** (`x-message-ttl`): a mensagem que passa do tempo na fila sai dela pelo
  **dead-letter** (`x-dead-letter-exchange` e `x-dead-letter-routing-key`). É assim que as filas de
  retry devolvem a mensagem para a fila principal.
- **Fila quorum**: replicada e durável. Desde o RabbitMQ 4.0, desiste de uma mensagem depois de 20
  entregas sem confirmação (`x-delivery-limit`) e a manda para o dead-letter, se houver; sem
  dead-letter, a mensagem é descartada (**documentação**).

## 2. Conexão e limites

- Imagem do compose: `rabbitmq:4-management-alpine`. Painel em `http://localhost:15672`.
- Usuário e senha por `RABBITMQ_USER` e `RABBITMQ_PASSWORD`. Na aplicação, `RabbitMQ__Host`,
  `RabbitMQ__Port`, `RabbitMQ__Usuario` e `RabbitMQ__Senha`.
- Uma conexão por processo (`ConexaoDoRabbitMq`), aberta na primeira vez que alguém precisa dela. Na API,
  o publicador do outbox e o consumidor dos avisos de status dividem a mesma.
- Canal não é dividido entre threads que publicam; confirmações de um consumidor com concorrência
  precisam de exclusão mútua (**documentação**). O worker usa um canal para consumir e confirmar e
  outro, com confirmação, para republicar, cada um atrás de um `SemaphoreSlim`.
- A versão 7 é toda assíncrona: `CreateConnectionAsync`, `CreateChannelAsync(CreateChannelOptions)`,
  `BasicPublishAsync`, `BasicAckAsync`, `AsyncEventingBasicConsumer.ReceivedAsync`
  (**documentação**).
- Publisher confirm na 7: `new CreateChannelOptions(publisherConfirmationsEnabled: true,
  publisherConfirmationTrackingEnabled: true)`. Com o acompanhamento ligado, `BasicPublishAsync` só
  termina com a confirmação e lança `PublishException` se o broker recusar (nack) ou devolver a
  mensagem (`mandatory` sem fila) (**documentação**).
- Com o acompanhamento ligado, o cliente acrescenta a toda mensagem publicada o header
  `x-dotnet-pub-seq-no`, com o número de sequência da publicação no canal. É por ele que o cliente
  liga um `basic.return` à publicação que o broker devolveu, porque a devolução não traz o delivery
  tag; o header só sai com o acompanhamento desligado (**código do cliente 7.3.1**,
  `Channel.BasicPublish.cs` e `Channel.PublisherConfirms.cs`). Fica na mensagem: tirá-lo exigiria
  refazer à mão o acompanhamento das confirmações e das devoluções, que é o que garante que a
  `OrderCreated` sem fila falhe a publicação e fique no outbox. O consumidor ignora o header.
- Concorrência do consumidor: `CreateChannelOptions.ConsumerDispatchConcurrency` (10 no worker).
  Acima de 1, as entregas rodam em paralelo e a ordem não é garantida (**documentação**).
- O corpo da entrega (`BasicDeliverEventArgs.Body`) só vale dentro do tratador. O worker termina de
  usar o corpo, inclusive para republicar, antes de sair dele (**documentação**).
- Recuperação automática (`AutomaticRecoveryEnabled`, padrão ligado) e de topologia
  (`TopologyRecoveryEnabled`): refaz a conexão a cada 5 segundos, reabre os canais, redeclara
  exchanges e filas e religa os consumidores. Não vale para a primeira conexão, e canal fechado por
  erro de canal não é refeito (**documentação**). Por isso o worker e o consumidor de avisos da API
  tentam a primeira conexão de novo a cada 5 segundos, e o publicador recria o canal se a conexão está
  aberta e o canal não.
- Fila com nome dado pelo broker (declarada com nome vazio) é recuperada com um nome novo, e a
  recuperação leva as ligações e os consumidores para o nome novo (**documentação**; **visto na prática
  em 16/12/2026**, teste `Com_o_RabbitMQ_parado_e_iniciado_de_novo_o_consumo_volta_sozinho` e no compose).
- Broker parado e iniciado de novo com o compose de pé: a API volta a publicar e o worker volta a
  consumir sozinhos, em até 10 segundos (**visto na prática em 16/12/2026**).

## 3. Operações deste projeto

Topologia declarada pela própria aplicação (`Topologia`) ao abrir um canal, no publicador, no worker e
no consumidor de avisos da API:

| peça | tipo | detalhe |
|---|---|---|
| `pedidos` | exchange topic, durável | recebe todos os eventos de pedido |
| `pedidos.processamento` | fila quorum, durável | ligada a `pedido.criado`, consumida pelo worker; dead-letter para `pedidos.dlx` |
| `pedidos.processamento.retry.5s`, `.15s`, `.45s` | filas clássicas duráveis com TTL de 5, 15 e 45 s | dead-letter pela exchange padrão (`""`) com a chave `pedidos.processamento`: devolvem a mensagem para a fila principal |
| `pedidos.dlx` | exchange fanout, durável | dead-letter |
| `pedidos.processamento.dlq` | fila clássica durável | ligada a `pedidos.dlx` |
| fila por instância da API | exclusiva e auto-delete, nome dado pelo broker (`amq.gen-...`) | ligada a `pedido.status_alterado`, consumida pela própria instância e repassada ao SSE; some quando a conexão cai, sem dead-letter |

- Publicação: mensagem persistente, com publisher confirm. A linha do outbox só é marcada como
  enviada depois da confirmação. A `OrderCreated` vai com `mandatory`; a `OrderStatusChanged`, não.
- Consumo no worker: ack manual, prefetch de 10 e concorrência de 10.
- Consumo na API (avisos de status): ack manual, prefetch de 50 e uma entrega de cada vez, para os
  avisos de um pedido chegarem à tela na ordem. Aviso sem a conta certa ou ilegível é confirmado e
  descartado com log: não há retry nem DLQ para aviso de tela.
- O contrato das mensagens está em `docs/API.md` ("Mensagens na fila").

### Ver as filas, o retry e a DLQ no painel

1. Abrir `http://localhost:15672` e entrar com `RABBITMQ_USER` e `RABBITMQ_PASSWORD` do `.env`.
2. Aba **Queues and Streams**: `pedidos.processamento` (quorum) com 1 consumidor, as três filas de
   retry, a DLQ e uma fila `amq.gen-...` por instância da API, exclusiva (`Exclusive`), com 1
   consumidor e ligada a `pedido.status_alterado` (aba **Bindings** da fila). Em funcionamento normal, todas ficam vazias: o pedido passa pela principal em
   cerca de 5 segundos.
3. Clicar numa fila mostra os argumentos (tipo, TTL, dead-letter). Em **Get messages**, com
   **Ack mode: Nack message requeue true**, dá para ler uma mensagem da DLQ sem tirá-la de lá: as
   propriedades (`message_id`, `correlation_id`, `type`), os headers `tentativas` e `motivo` e o corpo.
4. Para ver o retry acontecer: criar um pedido e, durante os 5 segundos de espera, rodar
   `docker compose stop postgres`. A gravação do Finalizado falha, e a mensagem passa por `retry.5s`,
   `retry.15s` e `retry.45s`; se o banco não voltar em cerca de 65 segundos, termina na DLQ com
   `tentativas = 3`. Depois, `docker compose start postgres`.
5. A mesma informação sem o painel: `docker compose exec rabbitmq rabbitmqctl list_queues name type
   messages messages_unacknowledged`, ou `GET http://localhost:15672/api/queues` com o usuário do broker.

Mensagem na DLQ não é reprocessada sozinha. Para reprocessar, publicá-la de novo na exchange
`pedidos` com a chave `pedido.criado` e as mesmas propriedades: o consumidor é idempotente.

## 4. Erros e reentrega

- Sem ack (worker caiu ou parou na espera), o broker entrega de novo. O pedido está em Processando,
  o agregado reconhece a transição repetida e o worker segue para Finalizado (**visto na prática em
  16/12/2026**, teste `Worker_interrompido_durante_a_espera_e_retomado_e_o_pedido_termina_finalizado`).
- Erro de infraestrutura: o worker republica a mensagem na fila de retry da vez, com o header
  `tentativas` somado, espera a confirmação e confirma a original. Depois de 3 voltas pelo retry, a
  próxima falha vai para a DLQ (**visto na prática em 16/12/2026**: o caminho até a DLQ nos testes, com
  TTLs encurtados; no compose, com o Postgres parado na espera, a mensagem passou por `retry.5s`, `retry.15s`
  e `retry.45s` e o pedido terminou em Finalizado depois que o banco voltou).
- Erro de domínio e mensagem sem os dados de uma OrderCreated vão direto para a DLQ.
- Broker parado com a API de pé: a fila da instância some com a conexão. Na volta, a recuperação
  declara outra, liga e religa o consumidor; o stream SSE aberto continua o mesmo. Aviso publicado
  antes de a fila nova ficar ligada não tem para onde ir e se perde, o que só afeta a tela até a
  consulta seguinte.
- `x-delivery-limit` e o retry por republicação convivem: a republicação é uma mensagem nova, com a
  contagem de entregas zerada, e o limite de 20 só pega a mensagem que volta para a fila sem ack
  muitas vezes seguidas (worker caindo em toda entrega). Nesse caso ela vai para a DLQ pelo
  dead-letter da fila principal, e não some (inferência a partir da documentação; não forçado na prática).
- Broker cai entre publicar e confirmar: a publicação falha, a linha do outbox ganha `tentativas` e
  `ultimo_erro`, e sai no próximo ciclo depois que o broker volta. Se o broker tinha aceitado a
  mensagem, ela chega duas vezes, e o consumidor a reconhece pelo `message_id`.

## 5. Decisões para este projeto

| decisão | motivo |
|---|---|
| `RabbitMQ.Client` direto, sem MassTransit | a MassTransit 9 tem licença comercial, e o código direto deixa a confiabilidade explícita |
| Retry por filas com TTL, e não por plugin de mensagem atrasada | funciona na imagem oficial, sem plugin |
| Três filas de retry (5 s, 15 s, 45 s) | TTL por fila evita o bloqueio de cabeça de fila que o TTL por mensagem causa |
| Eventos de status também saem pelo outbox | a transição e o evento ficam na mesma transação |
| Fila principal com dead-letter para `pedidos.dlx` | o limite de entregas da fila quorum não descarta a mensagem |
| `OrderCreated` com `mandatory`, `OrderStatusChanged` sem | pedido criado precisa chegar ao worker; aviso de status sem nenhuma API de pé não é erro e não pode prender o outbox |
| Uma fila exclusiva por instância da API, e não uma fila compartilhada | cada instância precisa de todos os avisos, porque só ela conhece as telas que segura |

## 6. O que validar na prática

- [x] Declaração idempotente da topologia em subida repetida (cada teste e cada subida declara de novo).
- [x] Publisher confirm com o broker fora: a linha fica pendente, com `tentativas` e `ultimo_erro`, e sai quando ele volta.
- [x] Reentrega depois de derrubar o worker durante a espera de 5 segundos.
- [x] Caminho completo de retry até a DLQ, com os três tempos (encurtados no teste).
- [x] Health check da API e do worker quando o broker cai e quando volta.
- [x] Fila exclusiva da API some quando a conexão cai e é recriada na volta, com o consumidor religado.
