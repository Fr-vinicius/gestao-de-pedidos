# Arquitetura

Como o sistema é organizado. O contrato HTTP e das mensagens está em `docs/API.md`.

---

## Decisões e motivos

| tema | decisão | motivo |
|---|---|---|
| Runtime | .NET 10 (`net10.0`) | LTS, com suporte até novembro de 2028. |
| API | Minimal APIs agrupadas por contexto | Um grupo por contexto, um método por rota. |
| Casos de uso | Um handler por caso de uso, injetado | São poucos casos de uso. Não precisa de mediador. |
| Acesso a dados | EF Core com Npgsql | Migrations, interceptors e mapeamento de objetos de valor. Leitura com `AsNoTracking` e projeção em DTO. |
| Banco | Um schema por contexto, nada em `public` | Dono e permissão definidos por contexto. |
| Mensageria | RabbitMQ com `RabbitMQ.Client` | Fila de tarefas com ack, retry e dead-letter. |
| Publicação | Outbox na mesma transação do pedido | Pedido e mensagem são gravados juntos, ou nenhum dos dois. |
| Tempo real | SSE com fallback para polling | O fluxo é só do servidor para o navegador. |
| Validação | Nativa das Minimal APIs na borda, invariantes no domínio | Entrada conferida na borda, regra de negócio no agregado. |
| Falhas | `Resultado` com erro tipado, do domínio ao endpoint | A mesma falha tem um tratamento só. Exceção fica para defeito e infraestrutura. |
| Erros | ProblemDetails (RFC 9457) | Formato padrão, com um tratamento só no frontend. |
| Ids | UUID v7 | Não expõe volume e mantém a ordem de inserção no índice. |
| Recurso de outra conta | 404 | Não confirma que o recurso existe. |
| Isolamento | Três camadas: aplicação, modelo e RLS | O banco bloqueia mesmo se uma consulta esquecer o filtro. |
| Idioma | Domínio em português, termos de framework em inglês | O enunciado define os termos em português. |
| Organização | Seis projetos, uma pasta por contexto | Fronteiras conferidas por testes de arquitetura. |
| Leitura e escrita | CQRS leve | Comando passa pelo agregado. Consulta lê direto em DTO. |
| Frontend | React 19, Vite e TypeScript | Aplicação autenticada, sem renderização no servidor. |
| Arquitetura do frontend | Funcionalidades com camadas leves (`api`, `model`, `hooks`, `components`) e `shared/` global | Isola o contrato da API e as regras de tela. |
| Administração do banco | Adminer | Leve no compose. |
| Observabilidade | OpenTelemetry com Aspire Dashboard | Traces, métricas e logs por OTLP em um contêiner. |
| Testes de integração | Testcontainers | Postgres e RabbitMQ reais, descartáveis. |
| Golden tests | Verify | JSON aprovado fica versionado e é comparado a cada execução. |
| Asserções | Shouldly | Licença aberta. |
| Ponta a ponta | Playwright | Roda contra o ambiente do compose. |
| IA | Tool calling com funções tipadas | O modelo escolhe a função. O servidor executa com o isolamento da conta. |
| Provedor de IA | Claude API, SDK `Anthropic` para C#, modelo configurável | SDK oficial e schema estrito nas ferramentas. |
| Repositório | GitHub, com a `main` protegida | Uma branch e um pull request por fase. |

---

## Arquitetura geral

```mermaid
flowchart LR
  subgraph Navegador
    FE[Frontend React]
  end
  FE -- HTTPS /api --> NG[Nginx]
  NG --> API[API .NET]
  API -- EF Core --> PG[(PostgreSQL)]
  API -- SSE --> NG
  OP[Publicador do outbox<br/>BackgroundService na API] -- lê outbox --> PG
  OP -- publica --> MQ[(RabbitMQ)]
  MQ -- pedido.criado --> WK[Worker .NET]
  WK -- transições e outbox --> PG
  MQ -- pedido.status_alterado --> API
  API -- tool calling --> LLM[Provedor de IA]
  API & WK -. OTLP .-> JG[Aspire Dashboard]
  AD[Adminer] --> PG
```

- O frontend é servido pelo Nginx, que também faz o proxy de `/api` para a API. Assim navegador, frontend e API ficam na mesma origem, o cookie de refresh é primário e não é preciso liberar CORS.
- O publicador do outbox roda dentro da API como BackgroundService.
- O worker é um processo separado (Worker Service do .NET).
- O worker grava a mudança de status no outbox, na mesma transação da transição. O publicador do outbox envia para a exchange de eventos. Cada instância da API tem uma fila própria ligada a esses eventos e repassa cada um, por SSE, só aos navegadores da conta dona do pedido (ver "Tempo real").

---

## Fluxo de um pedido

```mermaid
sequenceDiagram
  participant N as Navegador
  participant A as API
  participant B as Postgres
  participant P as Publicador do outbox
  participant R as RabbitMQ
  participant W as Worker
  N->>A: POST /orders (Idempotency-Key)
  A->>B: transação: chave de idempotência + pedido Pendente + histórico + outbox
  A-->>N: 201 com o pedido
  P->>B: lê outbox pendente
  P->>R: publica OrderCreated (publisher confirm)
  P->>B: marca outbox como enviado
  R->>W: entrega a mensagem
  W->>B: transação: Processando + histórico + outbox
  P->>R: publica OrderStatusChanged
  W->>W: espera 5 segundos
  W->>B: transação: Finalizado + histórico + outbox + mensagem processada
  W->>R: ack
  P->>R: publica OrderStatusChanged
  R->>A: OrderStatusChanged
  A-->>N: evento SSE da conta
  N->>N: atualiza a linha e mostra o toast
```

### O que acontece quando algo falha

| falha | resultado |
|---|---|
| Duplo clique ou reenvio do formulário | Mesma Idempotency-Key, mesma resposta, nenhum pedido novo. |
| API cai depois do commit e antes de publicar | A linha do outbox continua pendente e o publicador envia quando voltar. |
| Publicador cai depois de publicar e antes de marcar | A mensagem sai de novo. O consumidor reconhece pela tabela de mensagens processadas e pelo agregado. |
| Worker cai durante a espera de 5 segundos | Sem ack, o RabbitMQ entrega de novo. O pedido está em Processando, a transição repetida é reconhecida e o worker segue para Finalizado. |
| Erro inesperado no worker | Retry com espera crescente (5 s, 15 s e 45 s). Depois de 3 tentativas, a mensagem vai para a dead-letter queue, sem se perder. |
| Conexão SSE cai ou o token vence | O frontend passa a consultar a cada 3 segundos, renova o token se precisar e tenta reconectar. |

---

## DDD

### Linguagem ubíqua

O enunciado fala em português e define os termos, então o domínio usa esses termos. O próprio enunciado mistura idiomas no contrato (rota `/orders`, EventType `OrderCreated`, campos `cliente` e `data_criacao`), e o contrato segue o enunciado literalmente.

| onde | idioma | exemplos |
|---|---|---|
| Domínio e casos de uso | português | Pedido, Cliente, Produto, StatusDoPedido.Pendente, IniciarProcessamento(), CriarPedidoHandler |
| Termos técnicos de framework | inglês | Repository, Handler, DbContext, Middleware |
| Rotas | inglês, como o enunciado | /orders, /customers, /products, /auth, /analytics/ask |
| Campos do JSON | português em snake_case, como o enunciado | cliente, produto, valor, status, data_criacao |
| Valores de status | português, como o enunciado | Pendente, Processando, Finalizado |
| Mensagem da fila | como o enunciado | CorrelationId, EventType = OrderCreated |
| Tabelas e colunas | português em snake_case | pedidos, historico_status_pedido, conta_id |

Glossário:

| termo | significado |
|---|---|
| Conta | dona dos dados. Tudo pertence a uma conta. |
| Usuário | quem entra no sistema. Pertence a uma conta. |
| Cliente | quem compra. Cadastrado pela conta. |
| Produto | o que é vendido, com nome e preço. |
| Pedido | venda de um produto para um cliente, com valor e status. |
| Status | Pendente, Processando ou Finalizado, nessa ordem. |
| Histórico de status | cada mudança de status, com data e hora. |
| data_criacao | momento em que o pedido foi criado. |
| Tempo de aprovação | tempo entre a criação do pedido (Pendente) e o Finalizado, calculado pelo histórico. |

### Contextos delimitados

| contexto | tipo | responsabilidade |
|---|---|---|
| Pedidos | núcleo | criar pedido, regras de status, histórico |
| Catálogo | apoio | produtos e preço |
| Clientes | apoio | cadastro de clientes |
| Identidade | genérico | conta, usuário, login e tokens |
| Análises | apoio | perguntas sobre os pedidos, só leitura |

Mapa de contextos:

- O ContaId é o núcleo compartilhado entre todos os contextos.
- Pedidos depende de Catálogo e de Clientes só pelo id. No momento da venda, o pedido guarda uma cópia do nome do cliente, do nome do produto e do preço do produto, porque o produto pode mudar de preço depois e o pedido não pode mudar junto.
- Análises lê os dados de Pedidos e nunca escreve.
- O RabbitMQ e o provedor de IA ficam atrás de interfaces (camada anticorrupção). O domínio não conhece nenhum dos dois.

### Agregados

**Pedido** é a raiz do agregado. O histórico de status faz parte dele, e nada altera o status por fora.

| operação | regra | evento |
|---|---|---|
| Pedido.Criar(id, contaId, cliente, produto, valor, agora) | valor maior que zero, cliente e produto informados, status inicial Pendente, primeira linha do histórico | PedidoCriado |
| pedido.IniciarProcessamento(agora) | só sai de Pendente | StatusDoPedidoAlterado |
| pedido.Finalizar(agora) | só sai de Processando | StatusDoPedidoAlterado |

- Transição inválida (Pendente direto para Finalizado, ou voltar de Finalizado) gera erro de domínio.
- Transição repetida (pedir Processando com o pedido já em Processando) é reconhecida como já feita. Não gera evento nem linha nova no histórico, e devolve um resultado "já estava neste status". Isso torna o consumidor idempotente pelo próprio domínio.
- O pedido não é editado nem apagado depois de criado.

**Cliente** e **Produto** são agregados separados, cada um com o ContaId. Os dois podem ser alterados e excluídos. Cadastro que já tem pedido não é excluído: o caso de uso devolve conflito, e a chave estrangeira do pedido (`ON DELETE RESTRICT`) garante o mesmo no banco. Um pedido tem um produto só.

**Conta** e **Usuário** ficam no contexto de Identidade.

Agregados se referenciam só por id, nunca por objeto.

### Objetos de valor

| objeto | regra |
|---|---|
| ContaId, UsuarioId, PedidoId, ClienteId, ProdutoId | ids tipados sobre UUID v7, para o compilador impedir trocar um pelo outro |
| Dinheiro | reais, maior que zero no pedido, duas casas decimais. Valor com mais de duas casas é recusado, sem arredondar. O valor fica guardado com as duas casas (10.5 vira 10.50), e é assim que sai no JSON e nas mensagens |
| Email | formato válido, guardado em minúsculas e sem espaços |
| NomeDoCliente, NomeDoProduto | não vazio, até 120 caracteres, sem espaços nas pontas e com um espaço só entre as palavras |

Todos imutáveis e com igualdade por valor. No EF Core, mapeados com conversores ou ComplexProperty.

### Falhas

Falha esperada volta como `Resultado` com um `ErroDeDominio`, e nunca como exceção. O erro tem tipo, código estável e mensagem. O tipo decide a resposta da API em um único ponto:

| tipo | quando | resposta |
|---|---|---|
| `Validacao` | dado fora do formato ou do limite | 400 |
| `NaoAutorizado` | sessão inválida ou credencial que não confere | 401 |
| `NaoEncontrado` | não existe para esta conta | 404 |
| `Conflito` | esbarra em algo que já aconteceu ou está em andamento | 409 |
| `RegraDeNegocio` | dado válido, operação não permitida no estado atual | 422 |
| `Indisponivel` | um serviço de que a operação depende está desligado ou não respondeu a tempo (o módulo de perguntas) | 503 |

Exceção fica para defeito de programação e falha de infraestrutura. Um teste de arquitetura recusa classe de exceção no domínio e na aplicação.

Decidido por padrão na implementação do domínio:

| decisão | alternativa |
|---|---|
| Ids e objetos de valor usados por mais de um contexto ficam no núcleo compartilhado (`Comum`), e um contexto nunca depende de outro | cada id no próprio contexto |
| O id nasce fora do domínio e chega pronto às fábricas (`Pedido.Criar(id, ...)`), para os testes controlarem | gerar o id dentro do agregado |
| `Dinheiro` é sempre maior que zero, também no preço do produto | aceitar zero no preço |
| Senha errada durante o bloqueio não conta nem estende o prazo | cada tentativa renova os 15 minutos |

### Eventos de domínio e outbox

- O agregado registra os eventos de domínio numa lista interna.
- No SaveChanges, um interceptor recolhe esses eventos, converte cada um no evento de integração (a mensagem pública) e grava a conversão em `outbox_mensagens`, na mesma transação do pedido.
- Evento de domínio é interno e pode mudar à vontade. Evento de integração é contrato público e tem versão.
- O interceptor recolhe os eventos de qualquer agregado, pela interface `IAgregadoComEventos`, sem conhecer nenhum pelo nome. Evento de domínio sem mensagem definida faz a gravação falhar: nenhum evento some em silêncio.
- O seed de demonstração grava os pedidos, já Finalizado, por um contexto sem esse interceptor e com a conta na conexão: nenhuma mensagem vai para o outbox, e o publicador e o worker nunca recebem um pedido de demonstração.

### Repositórios e casos de uso

- Um repositório por agregado (IPedidoRepository, IClienteRepository, IProdutoRepository, IContaRepository). Interface na aplicação, implementação com EF Core na infraestrutura. Sem repositório genérico.
- CQRS leve. Comandos (CriarPedido, ProcessarPedido, CadastrarCliente, CadastrarProduto) passam pelo agregado. Consultas (ListarPedidos, ObterPedido, ferramentas da IA) leem direto em DTO, com AsNoTracking.
- A regra que envolve mais de um agregado (cliente e produto da mesma conta) fica no caso de uso CriarPedido. A chave estrangeira composta garante a mesma coisa no banco.
- O CriarPedido recebe cliente e produto em texto ou por id, nunca as duas formas do mesmo campo. Por id, usa o cadastro da conta. Em texto, sempre cadastra um novo, na mesma transação do pedido, mesmo que a conta já tenha outro com o mesmo nome: quem não escolhe um cadastro existente está cadastrando um novo. Cadastro novo só entra na gravação depois que o pedido inteiro foi aceito. O contrato está em `docs/API.md` ("Exemplos de pedidos").
- Alterar e excluir um cliente ou um produto, e conferir se ele tem pedido, rodam sob a trava do cadastro, a mesma trava consultiva presa à transação. A criação de pedidos pede a mesma trava ao usar o cadastro pelo id: ou o pedido chega antes e a exclusão é recusada com conflito, ou chega depois e já não encontra o cadastro. O pedido pede as travas sempre na mesma ordem, cliente antes de produto, para dois pedidos não se travarem um ao outro. Ninguém esbarra na chave estrangeira. A trava fica atrás das portas `IClienteRepository` e `IProdutoRepository`, e as chaves são `clientes:cliente:<id>` e `catalogo:produto:<id>`, com o id em 32 dígitos hexadecimais, sem hífens.
- As listas de cadastro leem direto em DTO e comparam por `lower(nome)`, a expressão do índice `(conta_id, lower(nome))`, que serve também à ordem padrão. A ordem por e-mail, preço ou data de cadastro ordena as linhas da conta sem índice próprio, como a lista de pedidos por valor.
- A paginação é uma regra só (`Paginacao`, em `Application/Comum`), usada por toda lista.
- O tempo vem do TimeProvider do .NET, injetado. Testes controlam o relógio, inclusive a espera de 5 segundos.
- O worker chama o caso de uso ProcessarPedido. A regra não fica no consumidor.

---

## Modelo de dados

Todas as datas em `timestamptz`, gravadas em UTC e exibidas no fuso America/Sao_Paulo. Dinheiro em `numeric(12,2)`. Ids em `uuid` (v7, gerado na aplicação).

Nada mora no schema `public`. Cada contexto tem o próprio schema, criado pelas migrations:

| schema | tabelas |
|---|---|
| `identidade` | contas, usuarios, refresh_tokens |
| `clientes` | clientes |
| `catalogo` | produtos |
| `pedidos` | pedidos, historico_status_pedido |
| `plataforma` | chaves_idempotencia, outbox_mensagens, mensagens_processadas e o histórico de migrations do EF Core |

| tabela | colunas principais | chaves e índices | RLS |
|---|---|---|---|
| identidade.contas | id, nome, criada_em | PK id | não (ver "Identidade") |
| identidade.usuarios | id, conta_id, nome, email, senha_hash, tentativas_falhas, bloqueado_ate, criado_em | PK id, UNIQUE email, FK conta_id | não (ver "Identidade") |
| identidade.refresh_tokens | id, usuario_id, familia_id, token_hash, expira_em, usado_em, revogado_em, criado_em | PK id, UNIQUE token_hash, FK usuario_id, índice familia_id | não (ver "Identidade") |
| clientes.clientes | conta_id, id, nome, email (opcional), criado_em | PK id, UNIQUE (conta_id, id), índice (conta_id, lower(nome)) | sim |
| catalogo.produtos | conta_id, id, nome, preco, criado_em | PK id, UNIQUE (conta_id, id), índice (conta_id, lower(nome)) | sim |
| pedidos.pedidos | conta_id, id, cliente_id, produto_id, cliente_nome, produto_nome, produto_preco, valor, status, data_criacao, atualizado_em | PK id, UNIQUE (conta_id, id), FK (conta_id, cliente_id) → clientes (conta_id, id), FK (conta_id, produto_id) → produtos (conta_id, id), CHECK status, CHECK valor > 0, índices (conta_id, data_criacao desc) e (conta_id, status) | sim |
| pedidos.historico_status_pedido | id, conta_id, pedido_id, status_anterior, status_novo, ocorrido_em | PK id, FK (conta_id, pedido_id) → pedidos (conta_id, id), UNIQUE (pedido_id, status_novo) | sim |
| plataforma.chaves_idempotencia | conta_id, chave, rota, hash_requisicao, situacao, status_http, resposta, criada_em, expira_em | PK (conta_id, chave) | sim |
| plataforma.outbox_mensagens | id (= MessageId), conta_id, tipo, versao, payload jsonb, correlation_id, traceparent, criada_em, enviada_em, tentativas, ultimo_erro | PK id, índice parcial em criada_em onde enviada_em é nulo | não (ver "Banco (Row Level Security)") |
| plataforma.mensagens_processadas | consumidor, message_id, processada_em | PK (consumidor, message_id) | não (ver "Banco (Row Level Security)") |

Pontos de destaque:

- As chaves estrangeiras compostas impedem que um pedido de uma conta aponte para o cliente ou o produto de outra.
- O `UNIQUE (pedido_id, status_novo)` do histórico é uma trava no banco contra transição duplicada, além da regra do agregado.
- O `CHECK` de status e de valor repete no banco as invariantes do domínio.
- `pedidos` guarda a cópia do nome do cliente, do nome do produto e do preço do produto no momento da venda.
- O nome não é único em clientes nem em produtos: a conta pode ter homônimos. O índice por `lower(nome)` serve aos filtros e à ordem padrão das listas de cadastro.
- `pedidos` usa token de concorrência (`xmin` do Postgres no EF Core). Duas escritas simultâneas no mesmo pedido geram conflito em vez de uma sobrescrever a outra.

Migrations: EF Core, aplicadas automaticamente na subida por um serviço `migrator` no compose, que roda com o usuário dono das tabelas e termina. A API e o worker só sobem depois que ele termina com sucesso. As políticas de RLS e os GRANTs entram na própria migration, em SQL.

Decidido por padrão na implementação da persistência:

| decisão | alternativa |
|---|---|
| As chaves estrangeiras do pedido para cliente e produto são conferidas no commit (`DEFERRABLE INITIALLY DEFERRED`). O EF Core não conhece essas chaves, porque cliente e produto são propriedades complexas do pedido, e pode enviar o INSERT do pedido antes do INSERT do cadastro criado na mesma transação. A recusa de exclusão (`RESTRICT`) continua imediata | chaves imediatas, com o caso de uso gravando o cadastro e o pedido em duas etapas |
| `historico_status_pedido` tem duas chaves para o pedido: a simples, por `pedido_id`, que o EF Core cria para a coleção do agregado, e a composta com `conta_id`, em SQL | editar a migration para trocar a chave gerada pela composta, deixando o modelo do EF Core diferente do banco |
| O histórico volta do banco sem ordem garantida, porque o EF Core não ordena coleção do agregado. `Pedido.Historico` devolve as linhas na ordem dos status, e ninguém precisa pedir ordem ao carregar | ordenar em cada consulta com `Include(...OrderBy(...))` |
| De duas sessões que fazem a mesma transição ao mesmo tempo, a segunda é barrada pelo `UNIQUE (pedido_id, status_novo)`, e não pelo `xmin`: o EF Core envia o INSERT do histórico antes do UPDATE do pedido. O `xmin` barra qualquer outra regravação da linha | `UNIQUE` adiado para o commit, para o conflito aparecer sempre como concorrência |
| `pedidos_app` não tem `DELETE` em pedidos e, no histórico, só tem `SELECT` e `INSERT`: o histórico só cresce | `UPDATE` também no histórico |
| `usuarios.conta_id` e `refresh_tokens.usuario_id` têm chave estrangeira com `RESTRICT` | `refresh_tokens` sem chave para o usuário |
| `chaves_idempotencia.resposta` é `text`, para o reenvio devolver o corpo como foi gerado. Em `jsonb`, o Postgres reordenaria os campos. Guarda um JSON com o `location` e o `corpo`, este escrito sem mudar uma letra | `jsonb`; coluna própria para o `Location` |
| O interceptor de conta confere toda entidade que tem `conta_id`, menos o usuário, que é gravado no cadastro e no login, antes de existir sessão | lista fixa das entidades conferidas |

---

## Isolamento entre contas

Três camadas. Qualquer uma sozinha já impede o vazamento.

### Aplicação

- O `conta_id` sai só do token. Nunca do corpo, da rota ou da query.
- Um serviço `ContaAtual` lê o `conta_id` das claims do token já validado e o expõe para o resto da aplicação.
- Um query filter global do EF Core aplica `conta_id` em toda consulta das entidades de negócio.
- Um interceptor de SaveChanges preenche o `conta_id` em toda inserção e recusa qualquer alteração em que o `conta_id` não seja o da conta atual.
- Recurso de outra conta responde 404.

### Modelo

- Chaves estrangeiras compostas com `conta_id` (ver "Modelo de dados").

### Banco (Row Level Security)

- `ENABLE ROW LEVEL SECURITY` e `FORCE ROW LEVEL SECURITY` em clientes, produtos, pedidos, historico_status_pedido e chaves_idempotencia.
- Política `USING` e `WITH CHECK` com `conta_id = nullif(current_setting('app.conta_id', true), '')::uuid`. Sem contexto definido, a comparação dá nulo e nenhuma linha aparece. A regra falha fechada.
- Um interceptor de conexão do EF Core executa `set_config('app.conta_id', <id>, false)` ao abrir a conexão. O pool do Npgsql limpa o estado da sessão quando a conexão volta para o pool, desde que a connection string não use `No Reset On Close=true`. Um teste de integração prova que duas requisições de contas diferentes, usando a mesma conexão do pool, não se enxergam.

Usuários do banco:

| usuário | uso | permissões |
|---|---|---|
| pedidos_owner | migrations | dono dos schemas e das tabelas |
| pedidos_app | API e worker | USAGE nos cinco schemas, CRUD em clientes, produtos, chaves de idempotência e identidade, pedido sem DELETE, histórico só com SELECT e INSERT, INSERT em outbox_mensagens, SELECT e INSERT em mensagens_processadas, EXECUTE na função de limpeza das chaves vencidas, sem BYPASSRLS, não é dono de nada, sem acesso ao `public` |
| pedidos_outbox | publicador do outbox | USAGE só em `plataforma`, SELECT e UPDATE só em outbox_mensagens |

As tabelas de outbox e de mensagens processadas não têm RLS porque são infraestrutura interna. Nenhuma rota da API lê essas tabelas, e o publicador lê todas as contas por definição.

O worker recebe o `conta_id` dentro da mensagem e define o mesmo contexto antes de tocar no pedido.

O canal de tempo real e as ferramentas da IA passam pelas mesmas camadas.

### Identidade

Cadastro e login do mesmo e-mail, e renovação e saída da mesma sessão, rodam em fila pela mesma trava consultiva do Postgres usada nos cadastros de clientes e produtos (`pg_advisory_xact_lock`, presa à transação). A trava fica atrás das portas dos repositórios de usuário e de refresh token, e quem confirma a transação é a unidade de trabalho. A exceção é a requisição com `Idempotency-Key`, em que quem confirma é a idempotência (ver "Idempotência").

contas, usuarios e refresh_tokens não têm RLS, porque o login precisa achar o usuário pelo e-mail antes de saber a conta. Essas tabelas só são acessadas pelos casos de uso de Identidade, e o teste de arquitetura garante que nenhum outro contexto as use.

---

## Idempotência

### Na API

O contrato está em `docs/API.md` ("Idempotência na API"). Aqui fica como ele é cumprido.

- Um filtro de endpoint, escrito uma vez só e aplicado aos POSTs que criam, sobre a porta `IRegistroDeIdempotencia`, implementada na infraestrutura com a tabela `chaves_idempotencia`.
- O filtro reserva a chave, roda o caso de uso e guarda a resposta de sucesso. Qualquer outra resposta desfaz a transação.
- Uma transação só. Ao reservar a chave, a idempotência abre a transação da requisição e fica com a confirmação. O caso de uso chama a unidade de trabalho como sempre: ela grava, mas não confirma. No fim, a idempotência grava a resposta e confirma tudo junto: a chave, o que o caso de uso gravou (com as mensagens do outbox) e a resposta. O que o caso de uso deixou para depois da confirmação (`IUnidadeDeTrabalho.DepoisDeConfirmar`, como a métrica `pedidos.criados`) roda só nesse commit, e é descartado se a transação for desfeita. Sem `Idempotency-Key`, nada muda: quem confirma é a unidade de trabalho.
- A requisição paralela com a mesma chave é reconhecida por uma trava consultiva tentada sem esperar (`pg_try_advisory_xact_lock`), com a chave `idempotencia:<conta>:<chave>`, e não por uma linha já confirmada. Se o processo cair no meio, o banco desfaz a transação e solta a trava.
- A chave vale por conta (a conta faz parte da chave primária e da trava, e a tabela tem RLS) e por 24 horas, contadas pelo TimeProvider. Chave vencida é apagada e gravada de novo na mesma transação.
- O hash da requisição é o SHA-256 do corpo já lido, escrito de volta com as opções de JSON da API.
- O worker apaga as chaves vencidas de todas as contas uma vez por hora (ver "Worker").

### No consumidor

São três travas.

1. A tabela `mensagens_processadas` com `(consumidor, message_id)`. Se a mensagem já foi concluída, o worker só confirma (ack).
2. O agregado reconhece a transição repetida (ver "Agregados").
3. O `UNIQUE (pedido_id, status_novo)` do histórico.

Detalhe que importa: a mensagem só é registrada como processada **na mesma transação que grava o Finalizado**, e não na primeira transação. Se fosse registrada junto com o Processando e o worker caísse durante a espera, a reentrega seria descartada e o pedido ficaria preso em Processando para sempre.

---

## Mensageria

### Topologia no RabbitMQ

| peça | tipo | detalhe |
|---|---|---|
| pedidos | exchange topic, durável | recebe todos os eventos de pedido |
| pedidos.processamento | fila quorum, durável | ligada a `pedido.criado`, consumida pelo worker. Dead-letter para `pedidos.dlx` |
| pedidos.processamento.retry.5s, .15s e .45s | filas duráveis com TTL de 5, 15 e 45 s | cada uma devolve a mensagem para a fila principal depois do tempo (dead-letter pela exchange padrão, com a chave `pedidos.processamento`). A espera cresce a cada tentativa |
| pedidos.dlx | exchange fanout, durável | dead-letter |
| pedidos.processamento.dlq | fila durável | ligada a `pedidos.dlx`. Mensagens que passaram do limite de tentativas ou que não têm como ser processadas |
| fila por instância da API | exclusiva, apagada quando a conexão cai, com o nome dado pelo broker (`amq.gen-...`) | ligada a `pedido.status_alterado`, consumida pela própria instância (`ConsumidorDeStatus`) e repassada ao SSE. Sem dead-letter |

A classe `Topologia` (`Pedidos.Infrastructure/Mensageria`) declara tudo isso ao abrir um canal, no publicador, no worker e no consumidor de avisos da API. Declarar de novo com os mesmos argumentos não muda nada, e a recuperação automática do cliente redeclara a topologia quando o broker volta, inclusive a fila da instância, com um nome novo, ligada de novo e com o consumidor religado nela. O TTL fica gravado na fila: mudar uma espera exige apagar a fila de retry antes.

### Mensagem OrderCreated

Propriedades AMQP:

| propriedade | valor |
|---|---|
| message_id | id da linha do outbox (UUID) |
| correlation_id | PedidoId |
| type | OrderCreated |
| content_type | application/json |
| delivery_mode | persistente |
| headers | traceparent, conta_id, versao = 1, tentativas |

Corpo:

```json
{
  "event_type": "OrderCreated",
  "correlation_id": "0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90",
  "versao": 1,
  "pedido_id": "0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90",
  "conta_id": "0193f6a0-1d2e-7f40-8a11-5b6c7d8e9f01",
  "valor": 249.90,
  "data_criacao": "2026-12-17T14:32:05Z"
}
```

O `CorrelationId` (igual ao id do pedido) e o `EventType` aparecem nas propriedades AMQP (`correlation_id` e `type`) e no corpo (`correlation_id` e `event_type`), para ficarem visíveis em qualquer ferramenta.

### Mensagem StatusDoPedidoAlterado

Mesmas propriedades, `type = OrderStatusChanged`, routing key `pedido.status_alterado`, e corpo com `event_type`, `correlation_id`, `versao`, `pedido_id`, `conta_id`, `status_anterior`, `status_novo`, `ocorrido_em`, `cliente_nome` e `produto_nome` (para o toast).

### Publicador do outbox

- BackgroundService na API (`PublicadorDoOutbox`), com o usuário de banco `pedidos_outbox` (`ConnectionStrings__Outbox`), por Npgsql direto, sem o EF Core.
- A cada segundo, lê até 50 linhas pendentes, as mais antigas primeiro, com `FOR UPDATE SKIP LOCKED`, numa transação que fica aberta até o fim do ciclo. Mais de uma instância não publica a mesma linha.
- Publica cada linha com publisher confirm (`CreateChannelOptions` com confirmação e acompanhamento) e só marca `enviada_em` depois da confirmação do broker.
- Em falha, soma `tentativas`, grava `ultimo_erro` (tipo e mensagem da exceção, até 500 caracteres, sem corpo nem credencial) e tenta de novo no próximo ciclo. Com o broker fora do ar, todas as linhas do lote ficam pendentes. A recuperação automática do cliente refaz a conexão quando o broker volta.
- A `OrderCreated` é publicada com `mandatory`: se não chegar a nenhuma fila, o broker a devolve, e a linha continua pendente. A `OrderStatusChanged` não: é aviso, e sem nenhuma API de pé não há fila que a receba, o que não pode prender o outbox.
- Os eventos de status gerados pelo worker também passam pelo outbox, pelo mesmo interceptor.

### Consumidor

- `ConsumidorDePedidos`, um BackgroundService do worker. Ack manual, prefetch de 10 e concorrência de 10 (`consumerDispatchConcurrency`), para a espera de 5 segundos de um pedido não segurar os outros.
- Cada mensagem abre um escopo, põe a conta do header `conta_id` na sessão (`ContaDaMensagem`, que o interceptor leva para a conexão e para o RLS) e chama o caso de uso `ProcessarPedido`. O ack sai depois do commit do Finalizado.
- Erro de infraestrutura (exceção): o worker republica a mensagem, com as mesmas propriedades e o corpo, na fila de retry da vez (5 s, 15 s, 45 s), com o header `tentativas` somado, espera a confirmação do broker e só então confirma a original. A mensagem é processada até 4 vezes: a primeira e as 3 tentativas do retry. Se a quarta falhar, vai para a DLQ com `tentativas = 3`.
- Erro de domínio (pedido que não existe na conta da mensagem, transição inválida) vai direto para a DLQ, sem retry: repetir não muda o resultado. Mensagem sem os dados de uma OrderCreated (`message_id`, `correlation_id`, header `conta_id`, `type`) também.
- A mensagem que vai para o retry ou para a DLQ leva o header `motivo`: o código do erro de domínio, `mensagem.invalida` ou o tipo da exceção.
- Se a republicação falhar, a original volta para a fila (nack com requeue). Se o ack ou o nack não chegar ao broker, a mensagem volta quando o canal fechar ou for recuperado. Nos dois casos o consumidor idempotente a reconhece.
- A fila principal tem dead-letter para `pedidos.dlx`: o que a própria fila descartar (as filas quorum desistem de uma mensagem depois de 20 entregas sem confirmação, o `x-delivery-limit` padrão do RabbitMQ 4) vai para a DLQ, e não some.
- `docs/RABBITMQ.md` mostra como ver as filas, o retry e a DLQ no painel do RabbitMQ.

Decidido por padrão na implementação da mensageria:

| decisão | alternativa |
|---|---|
| Erro de domínio vai direto para a DLQ, sem retry | passar pelas três filas de retry antes |
| O retry conta 3 republicações: a mensagem é processada até 4 vezes antes da DLQ | 3 processamentos ao todo, sem usar a fila de 45 s |
| `pedidos.dlx` é fanout, e a DLQ recebe tudo o que chega nela | exchange direct com chave por fila de origem |
| As filas de retry e a DLQ são clássicas, só a principal é quorum | todas quorum |
| `OrderStatusChanged` é publicada sem `mandatory` | `mandatory` em todas, com uma API de pé obrigatória para o outbox andar |
| O publicador fala com o banco por Npgsql direto | um segundo `DbContext` só para o outbox |
| A retomada de um pedido em Processando espera os 5 segundos inteiros de novo | descontar o tempo já passado desde o Processando |
| Desligamento: o consumidor para de receber e as mensagens em andamento são interrompidas e voltam para a fila sem ack | esperar a espera de 5 segundos terminar |

---

## Worker

- Worker Service do .NET, processo e imagem próprios. O `Program` só registra o worker (`AddWorker`); o consumidor, a conexão com o broker e a limpeza moram em `Pedidos.Infrastructure` e entram por `AddProcessamentoDePedidos`.
- Para cada mensagem, o consumidor define a conta da mensagem na sessão e chama o caso de uso ProcessarPedido, que confere `mensagens_processadas`: se a mensagem já foi concluída, devolve "já processada", e o consumidor só faz ack.
- Senão, numa primeira transação, carrega o pedido da conta e chama `IniciarProcessamento` (se já estava em Processando, segue). A mensagem ainda não é registrada.
- Espera 5 segundos com `Task.Delay` e o TimeProvider, sem bloquear thread. A espera vem de `Processamento:EsperaSegundos` (padrão 5).
- Numa segunda transação, chama `Finalizar` e registra a mensagem como processada.
- Só então faz ack.
- Os eventos de status saem pelo outbox nas duas transações.
- Health check próprio: banco, broker e consumo (canal de consumo aberto). A cada 5 segundos o worker roda as verificações e renova um arquivo de batimento no diretório temporário; com alguma falha, apaga o arquivo. O healthcheck do compose roda `dotnet Pedidos.Worker.dll --healthcheck`, que só confere se o arquivo existe e tem menos de 15 segundos. Nenhuma porta é aberta.
- Desligamento gracioso: ao receber o sinal de parada, cancela o consumo, interrompe as mensagens em andamento (que saem sem ack e voltam para a fila) e fecha os canais.
- Limpeza das Idempotency-Keys vencidas: uma vez por hora (e na subida), o worker chama a função `plataforma.apagar_chaves_idempotencia_vencidas()`. A tabela tem RLS forçado e o worker só enxerga a conta da sessão, então quem apaga é a função, `SECURITY DEFINER`, dona `pedidos_owner`, com `search_path` fixo. Duas políticas só para `pedidos_owner` (`SELECT` e `DELETE`) deixam a função alcançar uma coisa: linha com `expira_em < now()`, de qualquer conta. O horário é o do banco, e quem chama não escolhe o que venceu. `EXECUTE` só para `pedidos_app`; `PUBLIC` não tem. Migration `LimpezaDeChavesVencidas`.

Decidido por padrão no worker:

| decisão | alternativa |
|---|---|
| Health check por arquivo de batimento, conferido pelo próprio executável | porta HTTP interna com `/health`; ou `--healthcheck` abrindo conexão nova com o banco e o broker a cada consulta |
| A limpeza roda de hora em hora | job externo agendado no compose |

Decisão do dono em 16/12/2026: a limpeza das chaves vencidas de todas as contas é feita pela função `SECURITY DEFINER`, com as duas políticas só para o dono, como descrito acima.

---

## Tempo real

O contrato está em `docs/API.md` ("Tempo real"). Aqui fica como ele é cumprido.

```mermaid
flowchart LR
  P[Publicador do outbox] -- OrderStatusChanged<br/>pedido.status_alterado --> X[(exchange pedidos)]
  X --> F1[fila exclusiva<br/>da instância 1]
  X --> F2[fila exclusiva<br/>da instância 2]
  F1 --> C[ConsumidorDeStatus<br/>Infrastructure]
  C -- IDistribuidorDeStatus --> D[DistribuidorDeStatus<br/>Api/TempoReal]
  D -- só a conta do aviso --> S[StreamDeStatus<br/>GET /orders/stream]
  S -- SSE --> N[Navegador]
```

- Consumo: `ConsumidorDeStatus` (`Pedidos.Infrastructure/Mensageria`), BackgroundService na API, registrado por `AddInfraestrutura`, sobre a mesma conexão do publicador. Declara a fila exclusiva da instância (`Topologia.DeclararFilaDaInstanciaAsync`), com ack manual, prefetch de 50 e uma entrega de cada vez, o que mantém a ordem dos avisos de um pedido.
- Cada mensagem: confere o `type`, lê a conta do header `conta_id`, lê o corpo e confere que a conta do corpo é a mesma. Com tudo certo, entrega a `OrderStatusChanged` à porta `IDistribuidorDeStatus` (`Pedidos.Application/Pedidos/TempoReal`) e confirma. Sem isso, registra no log só o `message_id`, confirma e descarta: é aviso de tela, sem retry nem DLQ.
- Distribuição: `DistribuidorDeStatus` (`Pedidos.Api/TempoReal`), singleton, guarda as conexões abertas por conta. Cada aviso entra na fila (`Channel` limitado a 100) de cada conexão da conta do aviso, sem esperar ninguém. Fila cheia encerra aquela conexão e a tira da lista. Conta sem conexão sai do dicionário.
- Stream: `StreamDeStatus` registra a conexão com a conta do token, manda os headers na hora e escreve cada aviso como evento `status`, no formato JSON da API, com flush por evento. Sem evento por 15 segundos, escreve o comentário de keep-alive. Termina quando o cliente sai, quando a API para (`ApplicationStopping`), quando o token vence (`exp`) e quando o distribuidor encerra a conexão; em todos os casos tira a conexão do distribuidor. O keep-alive e o vencimento usam o `TimeProvider`.
- O stream é escrito à mão porque o resultado nativo do .NET 10 (`TypedResults.ServerSentEvents`) não escreve comentário.
- Limite de streams: política de concorrência do limitador de requisições, 5 por usuário, sem fila de espera. A vaga fica presa enquanto o stream dura.
- Isolamento: o stream não lê o banco, então o query filter e o RLS não entram aqui. As duas pontas da conta são as mesmas de sempre: a conexão leva a conta do token, e o aviso leva a conta da mensagem, conferida no header e no corpo. Um teste com duas contas prova que o aviso de uma não chega à outra.
- Broker fora do ar: o stream continua aberto, com keep-alive. Quando o broker volta, a recuperação automática do cliente declara uma fila nova para a instância, liga de novo e religa o consumidor; as mudanças de status que esperavam no outbox saem depois disso. Um aviso publicado antes de a fila nova ficar ligada se perde, e a tela vê o status certo na consulta seguinte.
- O Nginx não segura os eventos: `proxy_buffering off` e `proxy_read_timeout 1h` no bloco de `/api/`, e o header `X-Accel-Buffering: no` na resposta.

---

## Frontend

As camadas e as regras de dependência estão na skill `frontend-design-engineer` (`references/module-architecture.md`) e são conferidas pelo `eslint-plugin-boundaries` no `npm run lint`.

Rotas: `/entrar` e `/cadastro` fora da moldura; `/pedidos` (a inicial, também em `/`), `/clientes` e `/produtos` dentro dela, todas com o botão do assistente; qualquer outra mostra "Página não encontrada".

Sessão no navegador:

- O access token fica só na memória do módulo `shared/api/http.ts`. Toda chamada autenticada leva `Authorization: Bearer`. O refresh token fica no cookie `HttpOnly`, fora do alcance do JavaScript.
- Em 401 de rota autenticada, o cliente renova com `POST /api/auth/refresh` e repete a chamada uma vez. As chamadas que recebem 401 juntas esperam a mesma renovação, porque duas renovações com o mesmo cookie derrubam a sessão no backend.
- Entre abas, a renovação passa pela trava do navegador (Web Locks), para duas abas abertas juntas não renovarem ao mesmo tempo. A renovação vai com `keepalive`: um F5 no meio dela não cancela a resposta, e o cookie novo não se perde.
- Ao abrir a tela (inclusive depois de F5), a sessão é recuperada pelo cookie antes de decidir entre login e app. Enquanto isso, as rotas do app mostram a moldura vazia, e o login mostra só um indicador depois de 300 ms.
- Renovação recusada, ou 401 de novo depois de renovar, encerra a sessão: o cache do TanStack Query é limpo e a tela volta ao login com "Sessão expirada. Entrar novamente para continuar.", guardando a rota para depois de entrar. Sair (`POST /auth/logout`) faz o mesmo sem o aviso e sem guardar a rota.
- A funcionalidade `auth` guarda o estado da sessão (recuperando, sem sessão, com sessão, falha ao recuperar) e o expõe às rotas e à moldura.

Tema: claro e escuro, no atributo `data-theme` do `<html>`. Na primeira visita segue a preferência do sistema; a escolha manual fica no `localStorage` (chave `tema`, o único dado guardado ali). O `public/tema.js` aplica o tema antes do primeiro desenho, para a página não piscar no tema errado. A moldura é escura nos dois temas: o menu e a topbar levam `data-theme="dark"`.

Decidido por padrão:

| decisão | alternativa |
|---|---|
| O tema não tem provedor React: o `useTema` lê o `data-theme` do `<html>` com `useSyncExternalStore` | contexto de tema em `src/app` |
| O tema antes do primeiro desenho sai de um arquivo em `public/`, porque a CSP só aceita script da própria origem | script embutido no `index.html`, com o hash dele liberado na CSP |
| Sem conexão (ou erro do servidor) ao recuperar a sessão mostra o erro e "Tentar novamente", em vez de mandar ao login | tratar como sessão ausente e abrir o login |
| Falha ao sair mantém a sessão e mostra o erro acima da página | limpar a sessão só no navegador, com o cookie ainda válido no servidor |
| A senha do login é só obrigatória no formulário, como no backend; o tamanho de 8 a 128 vale no cadastro | conferir o tamanho também no login |
| O Zod roda sem compilar validações (`jitless`), porque a CSP não libera `eval` | liberar `unsafe-eval` na CSP |
| Erro de rede em qualquer chamada: "Sem conexão com o servidor. Conferir a conexão e tentar novamente." | o exemplo do design system, que fala de dados de formulário salvos |
| 429 mostra o texto da API e, com `Retry-After`, "Tempo de espera: N segundos." | só o texto da API |

---

## Observabilidade

OpenTelemetry na API e no worker, com traces, métricas e logs exportados por OTLP (gRPC) para o Aspire Dashboard do compose. A configuração fica em `Pedidos.Infrastructure/Observabilidade` (`AddObservabilidade`), chamada pelo `Program` da API e do worker; a API acrescenta a instrumentação do ASP.NET Core. Sem `OTEL_EXPORTER_OTLP_ENDPOINT` (testes, `dotnet run` sem o painel), nada é exportado. A exportação é em lote e em segundo plano: com o painel fora do ar a telemetria se perde, e nenhuma requisição cai nem espera por ele.

### Traces

| span | onde | pai |
|---|---|---|
| requisição HTTP | ASP.NET Core, na API, menos `/health/live` e `/health/ready` | o `traceparent` de entrada, se houver |
| comandos SQL | Npgsql, na API e no worker, com o servidor, a porta e o banco, sem o usuário do banco | o span em andamento. Comando sem span em andamento não vira span |
| `publicar OrderCreated`, `publicar OrderStatusChanged` | publicador do outbox, com a marcação de enviada dentro | o `traceparent` guardado na linha do outbox |
| `consumir OrderCreated` | worker | o `traceparent` do header |
| `iniciar processamento`, `esperar processamento`, `finalizar pedido` | caso de uso `ProcessarPedido` | o consumo |
| `consumir OrderStatusChanged` | API, antes do SSE | o `traceparent` do header |
| requisições HTTP de saída | HttpClient | o span em andamento |

Como o trace atravessa a fila:

1. O interceptor do outbox grava na coluna `traceparent` o id do span em andamento, no formato W3C (`00-<trace id>-<span id>-<flags>`): no `POST /orders`, o da requisição; no worker, o da transição.
2. O publicador abre o span de publicação como filho desse traceparent e põe o traceparent do próprio span no header `traceparent`.
3. Quem consome lê o header e abre o span de consumo como filho dele.

Assim um trace só mostra o `POST /orders`, as gravações, a publicação, o consumo no worker, as duas transições com a espera entre elas e, de cada transição, a publicação da `OrderStatusChanged` e a entrega dela à API.

Os atributos levam ids (`conta_id`, `pedido_id`, `messaging.message.id`, `messaging.message.conversation_id`) e os atributos de mensageria do OpenTelemetry. Nunca levam corpo de requisição ou de mensagem, nome de cliente ou de produto, e-mail, senha ou token. Span com falha fica marcado com erro e com o código do erro de domínio ou o tipo da exceção.

### Métricas

| métrica | tipo | origem |
|---|---|---|
| as do ASP.NET Core (`http.server.request.duration` e as demais nativas) | | API |
| as do runtime (medidor `System.Runtime`: GC, memória, threads) | | API e worker |
| `pedidos.criados` | contador | `CriarPedido`, depois do commit |
| `pedidos.finalizados` | contador | `ProcessarPedido`, depois da gravação do Finalizado |
| `pedidos.tempo_de_processamento` | histograma, em segundos | de `data_criacao` ao Finalizado |
| `outbox.mensagens_pendentes` | gauge | publicador do outbox, no começo de cada ciclo |
| `mensageria.tentativas_de_retry` | contador, com `motivo` | worker, a cada mensagem enviada a uma fila de retry |
| `mensageria.mensagens_na_dlq` | contador, com `motivo` | worker, a cada mensagem enviada à DLQ |

As métricas dos pedidos ficam na aplicação (`MetricasDePedidos`, medidor `Pedidos.Application`), e as da mensageria na infraestrutura (`MetricasDaMensageria`, medidor `Pedidos.Mensageria`). O `motivo` é o código do erro de domínio, `mensagem.invalida` ou o tipo da exceção. No compose, as métricas saem a cada 5 segundos.

### Logs

- Estruturados, exportados por OTLP com `trace_id`, `span_id` e as propriedades do escopo. No console do compose, em JSON, com os mesmos campos.
- Toda requisição com sessão leva `conta_id` no escopo; toda mensagem consumida pelo worker leva `conta_id` e `pedido_id`.
- Sem dado pessoal: e-mail mascarado, sem senha, sem token, sem corpo. O SQL do EF Core continua só em aviso.

### Erros

Toda resposta de erro leva `trace_id` com o trace id da requisição (32 caracteres hexadecimais), o que se procura no painel.

### Abrir um trace no painel

1. Com o compose de pé, criar um pedido pela tela ou pela API.
2. Abrir `http://localhost:18888`, em Traces. O trace do pedido é o `POST orders` do recurso `pedidos-api`, com os spans de `pedidos-worker` dentro. Para um erro, buscar pelo `trace_id`.
3. Em Metrics, escolher o recurso e o medidor (`Pedidos.Application`, `Pedidos.Mensageria`, `System.Runtime`, `Microsoft.AspNetCore.Hosting`).
4. Em Structured logs, filtrar por `conta_id` ou `pedido_id`, ou abrir os logs a partir de um span.

Decidido por padrão:

| decisão | alternativa |
|---|---|
| Spans das transições e métricas dos pedidos na aplicação, com `ActivitySource` e `Meter` do próprio .NET, sem pacote | uma porta de telemetria na aplicação, implementada na infraestrutura |
| Comando SQL só vira span dentro de um trace, e a abertura de conexão física não vira span | todo comando e toda conexão viram span, inclusive o ciclo do outbox a cada segundo e o batimento do worker a cada 5 |
| `/health/live` e `/health/ready` fora dos traces | um trace a cada consulta do compose |
| Métricas do runtime pelo medidor nativo `System.Runtime` | o pacote `OpenTelemetry.Instrumentation.Runtime`, que no .NET 9 em diante só registra esse medidor |
| A instrumentação do ASP.NET Core entra pelo `Program` da API, porque o pacote traz o ASP.NET Core junto e o worker roda numa imagem sem ele | tudo em `AddObservabilidade`, com o worker na imagem do ASP.NET Core |
| `pedidos.criados` soma depois do commit: o caso de uso entrega a soma à unidade de trabalho (`DepoisDeConfirmar`), que a roda quando a transação é confirmada e a descarta quando é desfeita. Com `Idempotency-Key`, o commit é o da idempotência, e a requisição que cai antes dele e é refeita com a mesma chave conta uma vez só | somar no filtro de idempotência, que teria de saber de pedidos |
| O gauge de pendentes é um `count(*)` no índice parcial do outbox, no começo de cada ciclo | contar no fim do ciclo |
| Nomes de spans e métricas em português | os nomes em inglês das convenções do OpenTelemetry |
| Exportação só com `OTEL_EXPORTER_OTLP_ENDPOINT` definido | exportar sempre, para o endereço padrão (`localhost:4317`) |
| Métricas a cada 5 segundos no compose | o padrão de 60 segundos |

### Health checks

`/health/live` (processo) e `/health/ready` (Postgres e RabbitMQ) na API; no worker, Postgres, RabbitMQ e consumo, pelo arquivo de batimento (ver "Worker"). Cada verificação é registrada pela infraestrutura de quem ela confere; a API só expõe as rotas.

---

## Infraestrutura

### Serviços do compose

| serviço | imagem | porta no host | healthcheck | depende de |
|---|---|---|---|---|
| postgres | postgres (versão estável atual) | 5432 | pg_isready | |
| rabbitmq | rabbitmq com management | 5672 e 15672 (painel) | rabbitmq-diagnostics ping | |
| migrator | build próprio (aplica as migrations do EF Core e termina) | | termina com código 0 | postgres saudável |
| api | build próprio | interna (8080) | GET /health/ready | migrator concluído, rabbitmq saudável |
| worker | build próprio | nenhuma | `--healthcheck` do próprio executável, que confere o arquivo de batimento | migrator concluído, rabbitmq saudável |
| frontend | build próprio (Nginx servindo o build e fazendo proxy de /api) | 8080 | GET / | api saudável |
| adminer | adminer | 8081 | GET / | postgres saudável |
| observabilidade | Aspire Dashboard, recebendo OTLP | 18888 (interface) | GET na interface | |

- Um comando sobe tudo: `docker compose up --build`. Com `--wait`, o comando só devolve quando tudo estiver saudável. O `.env` fica fora do repositório, e copiar o `.env.example` para `.env` é preparação, não comando de subida. O `.env.example` traz valores que funcionam localmente como estão, marcados como de desenvolvimento.
- Todos os `depends_on` usam `condition: service_healthy` ou `service_completed_successfully`.
- Um script de inicialização do Postgres cria os usuários `pedidos_owner`, `pedidos_app` e `pedidos_outbox` com as senhas vindas do `.env`. Os nomes são fixos, porque os GRANTs ficam nas migrations.
- A topologia do RabbitMQ é declarada pela própria aplicação na subida, de forma idempotente.
- Dockerfiles em múltiplos estágios, rodando com usuário sem privilégio, com `.dockerignore`. Se a imagem final não tiver curl, o healthcheck usa um modo de verificação embutido no próprio executável.
- Volumes nomeados para os dados do Postgres e do RabbitMQ.
- A API não publica porta no host: só o Nginx a alcança. Por isso ela confia no `X-Forwarded-For` dele (`ASPNETCORE_FORWARDEDHEADERS_ENABLED`), e o limite de requisições por IP conta o navegador, e não o proxy.
- A origem permitida na renovação de sessão (`Sessao__OrigensPermitidas__0`) é o endereço publicado do frontend, fixo no compose ao lado da porta.
- A API e o worker recebem pelo bloco `x-telemetria` do compose o endereço e o protocolo do OTLP, o intervalo das métricas e o log de console em JSON com o escopo. O nome de cada serviço no painel vem de `OTEL_SERVICE_NAME` (`pedidos-api`, `pedidos-worker`).

### Variáveis de ambiente (.env.example)

| variável | exemplo | uso |
|---|---|---|
| POSTGRES_DB | pedidos | banco |
| POSTGRES_SUPERUSER_PASSWORD | trocar | superusuário do contêiner; só o script de inicialização usa |
| POSTGRES_OWNER_PASSWORD | trocar | senha do usuário `pedidos_owner` (migrations) |
| POSTGRES_APP_PASSWORD | trocar | senha do usuário `pedidos_app` (API e worker) |
| POSTGRES_OUTBOX_PASSWORD | trocar | senha do usuário `pedidos_outbox` (publicador do outbox) |
| RABBITMQ_USER / RABBITMQ_PASSWORD | pedidos / trocar | broker |
| JWT_SIGNING_KEY | valor de desenvolvimento no exemplo, trocar fora do ambiente local | assinatura do access token |
| JWT_ISSUER / JWT_AUDIENCE | pedidos-api / pedidos-web | validação do token |
| PROCESSAMENTO_ESPERA_SEGUNDOS | 5 | espera do worker |
| SEED_DEMO | true | cria as contas de demonstração |
| DEMO_EMAIL_1 / DEMO_SENHA_1 / DEMO_EMAIL_2 / DEMO_SENHA_2 | só para demonstração | contas de demonstração |
| ANTHROPIC_API_KEY / IA_MODELO | vazio / claude-haiku-5-5 | módulo de IA (opcional) |
| OTEL_EXPORTER_OTLP_ENDPOINT | http://observabilidade:18889 | traces, métricas e logs |

O `.env` real está no `.gitignore`. O README explica como copiar o `.env.example`. A chave do JWT do exemplo serve só para rodar localmente.

---

## Testes

| tipo | ferramenta | o que cobre |
|---|---|---|
| Unidade do domínio | xUnit e Shouldly | todas as transições válidas, as inválidas e a repetida, eventos gerados, objetos de valor (Dinheiro, Email, nomes) |
| Aplicação | xUnit com repositórios falsos e TimeProvider falso | casos de uso, regra de cliente e produto da mesma conta, pedido em texto que sempre cria o cadastro, mesmo com o nome repetido, pedido por id que usa o existente, e as duas formas no mesmo campo recusadas; no módulo de perguntas, cada ferramenta (argumento recusado, limite cortado, datas no fuso de São Paulo) e o laço com o modelo falso (8 rodadas, tempo esgotado, recusa, resposta cortada, falha do provedor) |
| Integração (+1) | Testcontainers com Postgres e RabbitMQ reais | ver a lista abaixo |
| Arquitetura | NetArchTest | direção das dependências e isolamento entre contextos |
| Golden (+2) | Verify | respostas JSON da API, sequência do histórico com as mensagens publicadas, evento do stream, fluxo da IA com modelo falso (ver "Golden tests") |
| Frontend: model e shared | Vitest, sem DOM | regras de status, schemas de validação com as mensagens, formatadores pt-BR, Dinheiro |
| Frontend: api | Vitest com MSW | mappers de DTO para modelo e de volta, envio da Idempotency-Key, renovação do token com chamadas paralelas, ProblemDetails virando erro de campo |
| Frontend: componentes | Vitest e Testing Library, com MSW simulando a API | componentes do `shared/ui` (estados, teclado, acessibilidade) e formulário de pedido (validação, botão desativado até o formulário completo, texto digitado sem escolher a sugestão indo em texto, mesma Idempotency-Key no reenvio), fila de toasts (máximo 3, pausa no hover), selo de status, formatadores |
| Ponta a ponta | Playwright com o compose de pé | cadastro, login, criar pedido, ver o toast de Finalizado, segunda conta sem ver o pedido |

Testes de integração obrigatórios:

1. Criar pedido grava o pedido, o histórico e a linha do outbox na mesma transação.
2. O publicador envia a mensagem com CorrelationId = PedidoId e EventType = OrderCreated.
3. O pedido chega a Finalizado passando por Processando, com o histórico completo.
4. A mesma mensagem entregue duas vezes não duplica transição nem histórico.
5. O worker interrompido durante a espera é retomado e o pedido termina em Finalizado.
6. Uma mensagem que falha sempre vai para a DLQ depois de 3 tentativas.
7. A mesma Idempotency-Key com o mesmo corpo não cria um segundo pedido e devolve a mesma resposta.
8. A mesma Idempotency-Key com corpo diferente devolve 422.
9. A conta A não lê, não lista e não referencia nada da conta B, pela API.
10. Com o usuário `pedidos_app`, um SQL direto sem filtro não devolve linhas de outra conta (RLS).
11. Duas requisições de contas diferentes reaproveitando a mesma conexão do pool não se enxergam.
12. Login bloqueia depois de 5 tentativas erradas.
13. Refresh token reutilizado derruba a família inteira.
14. O health check fica indisponível quando o RabbitMQ cai.

A telemetria é conferida em memória, com `ActivityListener` e `MeterListener`, sem coletor de verdade: a publicação filha do traceparent do outbox e com o próprio span no header, o consumo no worker e na API filho do span do header, as três etapas do processamento filhas do consumo, o `trace_id` do erro igual ao trace da requisição, os spans do banco sem o usuário do banco, o valor de cada métrica própria, e a API que cria pedido e para sem erro com o coletor fora do ar.

Nos testes da mensageria nada espera o tempo de verdade. O worker roda com um `FakeTimeProvider`, que o teste adianta 5 segundos a cada consulta da condição, e as filas de retry do broker de teste esperam 100, 200 e 300 ms (`RabbitMQ:EsperasDeRetry`, que só os testes mudam). O worker de teste é montado pelo mesmo registro do `Program` (`WorkerDeTeste`), e o publicador de teste é a mesma classe da API, rodando um ciclo por chamada (`PublicadorDeTeste`). O teste que derruba o broker usa um contêiner só dele. O broker de teste é dado por pronto quando aceita uma conexão AMQP pela porta do host (`BrokerAceitaConexao`), e não pela linha "Server startup complete" do log: num reinício logo depois da subida, a espera padrão do Testcontainers acha a linha da subida anterior e libera o teste com o broker ainda no boot.

Testes de arquitetura obrigatórios:

- Domain não referencia EF Core, RabbitMQ, ASP.NET nem nenhum pacote externo.
- Application não referencia Infrastructure.
- Api e Worker não usam o DbContext direto, só casos de uso.
- Um contexto não usa classes internas de outro, e só Identidade usa as tabelas de identidade.
- Na API, só o conversor de erros olha o tipo do erro, e nenhum endpoint monta resposta de erro.
- Só a infraestrutura conhece o SDK da Claude API: domínio, aplicação, API e worker não o referenciam.
- Análises só lê (nenhuma porta de escrita nem agregado), e nenhum outro contexto depende dela.
- No frontend, as regras de dependência entre pastas, entre funcionalidades e do `shared/` (eslint-plugin-boundaries).

Comandos: `npm run verify` na raiz roda tudo. Só o backend: `dotnet test` dentro de `backend/`. Só o frontend: `npm test` dentro de `frontend/`. Ponta a ponta: `npm run e2e`, com o compose de pé (`docker compose up --build --wait`); fica fora do `npm run verify`, que roda sem o compose.

### Pipeline

`azure-pipelines.yml` roda em pull request para a `main` e em push na `main`, num agente Linux hospedado pela Microsoft, em duas etapas:

1. Gate: o .NET do `global.json`, Node 22, `npm ci` no frontend e `npm run verify`. Integração e golden usam o Docker do agente pelo Testcontainers.
2. Ponta a ponta, só se o gate passou: o `.env` sai do `.env.example` (a chave do provedor de IA fica vazia, então nenhum teste chama a Claude API), `docker compose up --build --wait`, Chromium do Playwright e `npm run e2e`. Em falha, o relatório do Playwright e os logs do compose ficam como artefatos da execução. O compose é derrubado no fim, com os volumes.

O pipeline é ligado ao repositório no Azure DevOps (Pipelines, novo pipeline apontando para o `azure-pipelines.yml`). Para os pull requests do GitHub, a ligação usa uma conexão de serviço com o GitHub.

### Ponta a ponta

Ficam em `frontend/e2e` e rodam no Chromium contra `http://localhost:8080` (`E2E_BASE_URL` troca o endereço). São dois testes, um por largura de tela:

- Desktop (1440 px): cadastro de conta nova pela tela, sair e entrar de novo, criar pedido com cliente e produto digitados, ver o pedido na lista antes de terminar, receber o aviso de Finalizado e ver a linha mudar sem recarregar a página, abrir o detalhe com o histórico Pendente, Processando e Finalizado, e uma segunda conta, em outra sessão do navegador, com a lista vazia e "Pedido não encontrado." no link direto do pedido da primeira.
- Celular (390 px): o mesmo fluxo do pedido, com a conta criada pela API.

Cada execução cria contas novas, com e-mail `e2e-…@pedidos.test` e senha gerada na hora, e não depende das contas de demonstração. Os testes rodam um de cada vez: as três contas da suíte cabem no limite de cadastro (3 por minuto por IP), e numa segunda execução dentro do mesmo minuto o teste espera o tempo do `Retry-After` do 429 e tenta de novo. O módulo de perguntas fica de fora: com a chave do provedor no `.env`, o teste chamaria a Claude API de verdade. Trace e captura só quando um teste falha, em `frontend/test-results`; o relatório HTML fica em `frontend/playwright-report`, os dois fora do git.

### Golden tests

Ficam em `backend/tests/Pedidos.GoldenTests`, com o mesmo suporte da integração (os arquivos de `Pedidos.IntegrationTests/Suporte` entram no projeto como links, sem cópia) e os mesmos contêineres descartáveis. Cada teste grava um arquivo aprovado ao lado dele, `<Classe>.<Teste>.verified.json` (ou `.txt`, no stream):

| arquivo | o que trava |
|---|---|
| `Api/IdentidadeGoldenTests` | cadastro, login e `/auth/me`, com o cookie e o `Cache-Control`; os erros de validação, e-mail repetido, o 401 genérico do login e o 401 sem token |
| `Api/ClientesGoldenTests`, `Api/ProdutosGoldenTests` | POST com `Location`, a resposta repetida pela idempotência, lista com os headers de paginação, detalhe, PUT, o 409 da exclusão com pedido, o 204, e os erros de validação, idempotência e 404 |
| `Api/PedidosGoldenTests` | POST em texto e por id, a repetição, os 400 de validação, o 404 de cadastro, a lista com filtros, o detalhe com o histórico e o resumo |
| `Api/RespostasDoFrameworkGoldenTests` | rota que não existe (404 com sessão, 401 sem), id que não é UUID e corpo que não é JSON |
| `Api/PerguntasGoldenTests` | o fluxo de `POST /analytics/ask` com o modelo falso: as instruções e as ferramentas com os schemas, o que o modelo recebe em cada volta (inclusive o argumento recusado) e a resposta; os erros (desligado, validação, 401, provedor fora, tempo esgotado); e `GET /analytics/ask/status` ligado, desligado e sem token |
| `Mensageria/HistoricoDoPedidoGoldenTests` | um pedido levado pelo worker até Finalizado: o detalhe com as três linhas do histórico e as três mensagens publicadas (propriedades AMQP, headers e corpo) |
| `TempoReal/EventoDeStatusGoldenTests` | `GET /orders/stream` como texto: os headers, um evento `status` e o keep-alive |

O que varia a cada execução não entra no arquivo:

- As datas saem de relógios falsos parados em 17/12/2026 14:32:05 UTC (`RelogioDaApi`, `RelogioDoWorker`), e o teste anda o relógio quando precisa de dois instantes. Por isso as datas ficam no arquivo como a API escreve, e o formato do contrato fica à vista. Como o token é emitido nesse dia, só nos golden a validade do access token é conferida pelo mesmo relógio falso; emissor, audiência e assinatura continuam conferidos. O worker só anda os 5 segundos depois que a espera começou, e o histórico sai sempre com 14:32:05, 14:32:06 e 14:32:11.
- Ids viram `Guid_1`, `Guid_2`..., inclusive dentro de um texto como o `Location`, e o mesmo id ganha o mesmo número no arquivo inteiro.
- `trace_id` vira `{trace_id}`, e o header `traceparent`, `{traceparent}`; o access token, `{access_token}`; o valor do cookie, `refresh_token={refresh_token}`.

Quando um golden falha, o Verify grava `<Classe>.<Teste>.received.json` ao lado do aprovado. Ler a diferença inteira. Se a mudança foi pedida, o `.received` substitui o `.verified` (renomear o arquivo), e a diferença entra no relatório como mudança de contrato, com o `docs/API.md` junto. Se não foi, o código está errado. O `.received` nunca é versionado (`.gitignore`), e o `.editorconfig` impede o editor de mexer no `.verified`.
