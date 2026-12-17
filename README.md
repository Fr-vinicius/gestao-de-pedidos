# Gestão de Pedidos

Sistema para criar, listar e detalhar pedidos. Ao criar um pedido, a API grava o pedido e a mensagem
`OrderCreated` na mesma transação (outbox), um publicador envia a mensagem ao RabbitMQ, e um worker
consome, muda o status para Processando e, 5 segundos depois, para Finalizado. A tela acompanha cada
mudança em tempo real.

Backend em .NET 10, frontend em React 19, PostgreSQL, RabbitMQ, observabilidade com OpenTelemetry e
um módulo de perguntas em linguagem natural sobre os pedidos, com a Claude API.

- [Como rodar](#como-rodar)
- [Roteiro para conferir](#roteiro-para-conferir)
- [Módulo de perguntas](#módulo-de-perguntas)
- [Arquitetura](#arquitetura)
- [Tecnologias e motivos](#tecnologias-e-motivos)
- [Requisitos e onde ver](#requisitos-e-onde-ver)
- [Bônus](#bônus)
- [Testes](#testes)
- [Decisões e limitações conhecidas](#decisões-e-limitações-conhecidas)
- [Estrutura e documentação](#estrutura-e-documentação)

---

## Como rodar

Pré-requisito: Docker com o Compose (`docker compose`).

```bash
cp .env.example .env
docker compose up --build
```

No PowerShell, a cópia é `Copy-Item .env.example .env`. O `.env.example` traz valores de
desenvolvimento local que funcionam como estão. Com `docker compose up --build --wait`, o comando só
devolve quando todos os serviços estão saudáveis.

Ordem de subida: `postgres`, `rabbitmq` e `observabilidade` primeiro; o `migrator`, que aplica as
migrations, cria as contas de demonstração e termina, e o `adminer`, depois do Postgres saudável; `api`
e `worker`, depois do migrator e do broker saudável; e o `frontend` (Nginx), depois da API saudável.

| o quê | endereço |
|---|---|
| Aplicação | http://localhost:8080 |
| API, pelo Nginx | http://localhost:8080/api (ex.: `/api/health/ready`, `/api/openapi/v1.json`) |
| Administração do banco (Adminer) | http://localhost:8081 |
| Painel do RabbitMQ | http://localhost:15672 (`RABBITMQ_USER` e `RABBITMQ_PASSWORD` do `.env`) |
| Observabilidade (Aspire Dashboard) | http://localhost:18888 |
| PostgreSQL e RabbitMQ (AMQP), para o desenvolvimento fora do compose | `localhost:5432` e `localhost:5672` |

As portas 8080, 8081, 15672, 18888, 5432 e 5672 precisam estar livres no host: um Postgres ou um
RabbitMQ já rodando na máquina impede a subida. A API não publica porta no host: só o Nginx a alcança.
A aplicação é aberta por `http://localhost:8080`, e não por `127.0.0.1` ou pelo IP da máquina: a
renovação da sessão só aceita essa origem (`Sessao__OrigensPermitidas__0` no `docker-compose.yml`), e
por outro endereço a sessão cai ao recarregar a página. Para derrubar o ambiente: `docker compose down`
(com `--volumes`, apaga também os dados).

### Como entrar

Com `SEED_DEMO=true` (o padrão do `.env.example`), o migrator cria duas contas de demonstração, cada
uma com 4 clientes, 4 produtos e 12 pedidos já finalizados:

| conta | e-mail | senha |
|---|---|---|
| 1 | `demo1@pedidos.local` | `demonstracao-1` |
| 2 | `demo2@pedidos.local` | `demonstracao-2` |

São credenciais só de demonstração, definidas no `.env.example` (`DEMO_EMAIL_*` e `DEMO_SENHA_*`). Uma
conta nova sai da tela de cadastro (`/cadastro`).

### Testar a API direto

Os três endpoints do enunciado respondem em `http://localhost:8080/api/orders`. Sem o prefixo `/api`,
o endereço é o da tela. Toda rota de pedido exige o token da sessão, e o `POST` exige o header
`Idempotency-Key` com um UUID novo a cada pedido. O corpo é o do enunciado.

```bash
API=http://localhost:8080/api
TOKEN=$(curl -s -X POST $API/auth/login -H 'Content-Type: application/json' \
  -d '{"email":"demo1@pedidos.local","senha":"demonstracao-1"}' | sed -E 's/.*"access_token":"([^"]+)".*/\1/')

curl -s -X POST $API/orders -H "Authorization: Bearer $TOKEN" -H "Idempotency-Key: $(uuidgen)" \
  -H 'Content-Type: application/json' -d '{"cliente":"Maria Souza","produto":"Teclado","valor":199.90}'
curl -s $API/orders -H "Authorization: Bearer $TOKEN"
curl -s $API/orders/<id devolvido no POST> -H "Authorization: Bearer $TOKEN"
curl -s $API/health/ready
```

O `uuidgen` existe no Linux e no macOS. No Windows, o caminho é o PowerShell:

```powershell
$api = 'http://localhost:8080/api'
$login = Invoke-RestMethod -Method Post "$api/auth/login" -ContentType 'application/json' -Body '{"email":"demo1@pedidos.local","senha":"demonstracao-1"}'
$auth = @{ Authorization = "Bearer $($login.access_token)" }
$pedido = Invoke-RestMethod -Method Post "$api/orders" -Headers ($auth + @{ 'Idempotency-Key' = [guid]::NewGuid().ToString() }) -ContentType 'application/json' -Body '{"cliente":"Maria Souza","produto":"Teclado","valor":199.90}'
Invoke-RestMethod "$api/orders" -Headers $auth
Invoke-RestMethod "$api/orders/$($pedido.id)" -Headers $auth
Invoke-RestMethod "$api/health/ready"
```

Repetindo o `GET /orders/{id}`, o status vai de Pendente a Processando e, 5 segundos depois, a
Finalizado; o detalhe traz também o `historico` das transições. Sem token, a resposta é 401; sem a
`Idempotency-Key`, ou com uma chave que não é UUID, 400. A mesma chave com o mesmo corpo devolve o
mesmo pedido sem criar outro. O token vale 15 minutos: depois disso, basta entrar de novo. Cliente e
produto em texto sempre criam um cadastro novo; para usar um existente, o corpo leva `cliente_id` e
`produto_id` no lugar dos nomes. O contrato completo está em `docs/API.md`, e o OpenAPI em
`/api/openapi/v1.json`.

### Adminer

Sistema PostgreSQL, servidor `postgres`, banco `pedidos`. O usuário `postgres` (senha
`POSTGRES_SUPERUSER_PASSWORD`) enxerga todas as contas. Com `pedidos_app` (senha
`POSTGRES_APP_PASSWORD`), o Row Level Security esconde todas as linhas de negócio até a sessão definir
a conta, como a aplicação faz:

```sql
select set_config('app.conta_id', '<id da conta>', false);
select * from pedidos.pedidos;
```

### Fora do compose

Para desenvolver com recarga: `npm run back:dev` sobe a API em http://localhost:5080, lendo o `.env` e
usando o Postgres e o RabbitMQ do compose pelas portas publicadas, e `npm --prefix frontend run dev`
sobe o Vite em http://localhost:5173, com proxy de `/api` para a API. O worker continua o do compose.

---

## Roteiro para conferir

1. Entrar com a conta 1 em http://localhost:8080 e criar um pedido em **Novo pedido**. Cliente e produto
   podem ser escolhidos da lista (usa o cadastro existente) ou digitados (cria um cadastro novo, mesmo
   com nome igual ao de outro).
2. Na lista, o pedido aparece como Pendente, passa a Processando e, 5 segundos depois, a Finalizado,
   sem recarregar a página, com um aviso a cada mudança e os cards de resumo atualizados.
3. Abrir o pedido: o painel mostra o histórico Pendente, Processando e Finalizado, com data e hora.
4. Em outra janela anônima, entrar com a conta 2: a lista não tem o pedido da conta 1, e o link direto
   dele responde "Pedido não encontrado.".
5. No Aspire Dashboard (http://localhost:18888), em **Traces**, abrir o `POST orders` do recurso
   `pedidos-api`: o mesmo trace mostra as gravações, a publicação, o consumo no `pedidos-worker`, as duas
   transições com a espera de 5 segundos entre elas e a entrega dos avisos à API. Toda resposta de erro
   traz `trace_id`, que é o id que se busca no painel.
6. No painel do RabbitMQ, em **Queues and Streams**: `pedidos.processamento` (quorum, com o worker
   consumindo), as filas `pedidos.processamento.retry.5s`, `.15s` e `.45s`, a DLQ `pedidos.processamento.dlq` e a
   fila exclusiva da API para os avisos de status. Para ver o retry, criar um pedido e, durante os 5
   segundos de espera, rodar `docker compose stop postgres`: a mensagem passa pelas filas de retry e, se
   o banco não voltar em cerca de 65 segundos, termina na DLQ com os headers `tentativas` e `motivo`.
   Depois, `docker compose start postgres`. O passo a passo está em `docs/RABBITMQ.md`.
7. Se o stream de tempo real cai (rede, token vencido, API reiniciando), a lista mostra "Atualização em
   tempo real pausada. Consultando a cada 3 segundos.", consulta a lista, o resumo e o detalhe aberto a
   cada 3 segundos e reconecta com espera crescente. Com o RabbitMQ parado, o stream continua aberto, e
   as mudanças de status esperam no outbox até o broker voltar.

---

## Módulo de perguntas

O **assistente** (botão redondo no canto inferior direito de toda tela com sessão, que abre um painel
de conversa) responde em linguagem natural sobre os pedidos da conta, como "Quantos pedidos
temos hoje?", "Qual o tempo médio para aprovar os pedidos?", "Quantos pedidos estão pendentes?" e "Qual
o valor total de pedidos finalizados este mês?".

Para ligar, preencher `ANTHROPIC_API_KEY` no `.env` com uma chave da Claude API e recriar a API:

```bash
docker compose up -d
```

O modelo sai de `IA_MODELO`: `claude-haiku-5-5` (padrão), `claude-sonnet-5-5` ou `claude-opus-5-5`. A chave fica só no `.env`, que não é
versionado.

Sem a chave, o módulo fica desligado: `GET /analytics/ask/status` responde `{"ativo": false}`,
`POST /analytics/ask` responde 503 com "Módulo de perguntas desativado. Configurar a chave do provedor
no .env.", o painel do assistente já abre com o aviso de módulo desativado, a mesma explicação e o campo
travado, e o resto do sistema funciona normalmente.

Como funciona:

- Tool calling com seis ferramentas tipadas e só de leitura (`contar_pedidos`, `somar_valor_pedidos`,
  `tempo_medio_aprovacao`, `listar_pedidos`, `ranking_produtos` e `ranking_clientes`). O modelo escolhe a
  ferramenta e os argumentos; o servidor executa a consulta com o isolamento da conta. O modelo nunca
  escreve SQL e nunca recebe nem escolhe a conta.
- Os períodos (`hoje`, `este_mes`...) são calculados pelo servidor no fuso America/Sao_Paulo, e os
  resultados já voltam formatados em pt-BR.
- **Tempo de aprovação** é o tempo entre a criação do pedido (Pendente) e o Finalizado, calculado pelo
  histórico de status.
- Limites no servidor: no máximo 8 rodadas de ferramenta, 20 segundos por pergunta, 300 caracteres,
  10 perguntas por minuto por usuário. A resposta traz as consultas usadas, que o assistente mostra numa
  linha recolhível no balão da resposta, para a resposta poder ser conferida.
- O texto da pergunta e o da resposta não vão para o log.

Situação: os testes usam um modelo falso de roteiro fixo e respostas gravadas no formato da Claude API,
sem chamar a API. Com a chave real, em 17/12/2026, 18 perguntas com resposta conhecida rodaram nos três
modelos: todos acertaram as 18, sem nenhum número inventado. O Haiku 5.5 virou o padrão por responder
mais rápido (p90 de 3,3 s) e custar menos (cerca de US$ 0,84 por mil perguntas). O detalhe está em
`docs/CLAUDE-API.md` ("O que validar na prática").

---

## Arquitetura

### Serviços e o caminho de um pedido

```mermaid
flowchart LR
  subgraph navegador["Navegador"]
    FE["Frontend React"]
  end
  subgraph compose["docker compose"]
    NG["frontend<br/>Nginx :8080"]
    API["api<br/>ASP.NET Core"]
    PUB["publicador do outbox<br/>dentro da api"]
    WK["worker<br/>.NET Worker Service"]
    MG["migrator<br/>migrations e seed"]
    PG[("postgres")]
    MQ[("rabbitmq")]
    OT["observabilidade<br/>Aspire Dashboard :18888"]
    AD["adminer :8081"]
  end
  LLM["Claude API"]

  FE -- "HTTP /api e SSE" --> NG
  NG -- "proxy /api" --> API
  MG -- "aplica migrations" --> PG
  API -- "pedido, histórico e outbox<br/>na mesma transação" --> PG
  PUB -- "lê o outbox" --> PG
  PUB -- "OrderCreated e OrderStatusChanged" --> MQ
  MQ -- "pedido.criado" --> WK
  WK -- "status, histórico e outbox" --> PG
  MQ -- "pedido.status_alterado" --> API
  API -- "evento SSE status" --> NG
  API -.->|"tool calling, opcional"| LLM
  API -.->|"OTLP"| OT
  WK -.->|"OTLP"| OT
  AD --> PG
```

### Sequência de um pedido

```mermaid
sequenceDiagram
  autonumber
  participant N as Navegador
  participant A as API
  participant B as PostgreSQL
  participant P as Publicador do outbox
  participant R as RabbitMQ
  participant W as Worker
  N->>A: POST /orders com Idempotency-Key
  A->>B: transação com pedido Pendente, histórico e outbox
  A-->>N: 201 Created, status Pendente
  P->>B: lê o outbox pendente
  P->>R: OrderCreated, CorrelationId = id do pedido, publisher confirm
  R->>W: entrega em pedidos.processamento
  W->>B: transação com Processando, histórico e outbox
  Note over W: espera 5 segundos
  W->>B: transação com Finalizado, histórico, outbox e mensagem processada
  W->>R: ack depois do commit
  P->>R: OrderStatusChanged, uma por transição
  R->>A: fila exclusiva da instância da API
  A-->>N: evento SSE status, só para a conta dona do pedido
  Note over N: atualiza a linha e mostra o aviso
```

### Retry e dead-letter

```mermaid
flowchart LR
  EX["exchange pedidos"] -- "pedido.criado" --> Q["pedidos.processamento<br/>quorum"]
  Q --> W["worker"]
  W -- "sucesso" --> ACK["ack depois do commit"]
  W -- "falha de infraestrutura<br/>1a, 2a e 3a" --> RT["retry.5s, retry.15s, retry.45s<br/>TTL da fila"]
  RT -- "TTL vence" --> Q
  W -- "4a falha ou erro de domínio" --> DLX["pedidos.dlx"]
  DLX --> DLQ["pedidos.processamento.dlq"]
```

### DDD e organização

Seis projetos, com a dependência sempre para dentro: `Api`, `Worker` e `Migrator` → `Infrastructure`
→ `Application` → `Domain`. Cinco contextos delimitados, cada um com a própria pasta: Pedidos (núcleo),
Catálogo, Clientes, Identidade e Análises (perguntas, só leitura).

- O agregado `Pedido` é o único que muda o status, na sequência Pendente → Processando → Finalizado.
  Transição inválida é erro de domínio; transição repetida é reconhecida como já feita, o que torna o
  consumidor idempotente pelo próprio domínio.
- O pedido guarda o nome do cliente, o nome e o preço do produto do momento da venda.
- Falha esperada é um `Resultado` com erro tipado, do domínio ao endpoint; o tipo do erro decide o
  status HTTP num ponto só, e toda resposta de erro é ProblemDetails com `trace_id`.
- CQRS leve: comando passa pelo agregado, consulta lê direto em DTO.
- As fronteiras (direção das dependências, contextos que não se tocam, domínio sem pacote externo,
  SDK da IA só na infraestrutura) são conferidas por testes de arquitetura. No frontend, o
  `eslint-plugin-boundaries` confere as camadas de cada funcionalidade.

### Isolamento entre contas

Todo dado de negócio pertence a uma conta, e o `conta_id` sai só do token. Três camadas, e qualquer uma
sozinha impede o vazamento:

1. Aplicação: query filter global do EF Core e interceptor que confere o `conta_id` em toda gravação.
2. Modelo: chaves estrangeiras compostas com `conta_id` (um pedido não aponta para cliente de outra
   conta).
3. Banco: Row Level Security com `FORCE`, e a API e o worker conectados com um usuário sem `BYPASSRLS`.

Recurso de outra conta responde 404. O stream de tempo real e as ferramentas da IA passam pelas mesmas
regras.

### Mensageria e confiabilidade

- **Outbox**: o pedido, o histórico e a mensagem são gravados na mesma transação. O publicador (dentro
  da API, com um usuário de banco que só enxerga o outbox) lê as linhas pendentes com
  `FOR UPDATE SKIP LOCKED`, publica com publisher confirm e só então marca como enviadas. As mudanças de
  status do worker saem pelo mesmo outbox.
- **Mensagem**: `correlation_id` = id do pedido e `type` = `OrderCreated` nas propriedades AMQP, e
  `correlation_id` e `event_type` no corpo.
- **Consumidor idempotente**, com três travas: a tabela `mensagens_processadas`, a transição repetida
  reconhecida pelo agregado e o `UNIQUE (pedido_id, status_novo)` do histórico. A mensagem só é
  registrada como processada na transação do Finalizado, e o ack sai depois do commit: se o worker cair
  durante a espera, a reentrega retoma o pedido e o leva a Finalizado.
- **Retry e DLQ**: erro de infraestrutura volta pelas filas de 5, 15 e 45 segundos; depois de 3
  tentativas, ou em erro de domínio, a mensagem vai para a DLQ com os headers `tentativas` e `motivo`.
  Nenhuma mensagem se perde.
- **Idempotência na API**: todo POST que cria exige `Idempotency-Key`. A mesma chave com o mesmo corpo
  devolve a mesma resposta sem criar outro pedido; com outro corpo, 422.
- **Tempo real**: cada instância da API tem uma fila própria ligada aos avisos de status e os repassa
  por SSE só à conta dona do pedido. Se o stream cai, a tela consulta a cada 3 segundos e reconecta com
  espera crescente.
- **Health checks**: `/health/live` e `/health/ready` na API. A prontidão responde 200 ou 503 e lista
  o estado de cada dependência (`postgres` e `rabbitmq`); no worker,
  Postgres, RabbitMQ e consumo, por um arquivo de batimento. O compose usa os dois, e `postgres`,
  `rabbitmq` e `frontend` também têm healthcheck.

### Segurança

- Login próprio: senha com o `PasswordHasher` do ASP.NET Core Identity, bloqueio de 15 minutos depois
  de 5 tentativas erradas, erro de login genérico.
- Access token JWT de 15 minutos, só em memória no navegador. Refresh token rotativo em cookie
  `HttpOnly`, `Secure` e `SameSite=Strict`, com hash no banco; reuso de um token já usado derruba a
  sessão.
- Rate limit no login, no cadastro, nas perguntas, nos streams e um geral por usuário.
- Nginx com Content-Security-Policy e os demais headers de segurança. Segredos só em variáveis de
  ambiente; logs sem senha, sem token e com e-mail mascarado.

O detalhe de cada ponto está em `docs/ARQUITETURA.md`, o contrato em `docs/API.md`, a operação do
broker em `docs/RABBITMQ.md` e a integração com a IA em `docs/CLAUDE-API.md`.

---

## Tecnologias e motivos

| tema | escolha | motivo |
|---|---|---|
| Backend | .NET 10 com ASP.NET Core Minimal APIs | LTS. Um grupo de rotas por contexto, com um handler injetado por caso de uso. |
| Acesso a dados | EF Core 10 com Npgsql | Migrations, interceptors (conta e outbox), query filter global e objetos de valor mapeados. Consultas com `AsNoTracking` e projeção em DTO. |
| Banco | PostgreSQL 17 | Row Level Security, travas consultivas e `SKIP LOCKED`, usados pelo isolamento, pela idempotência e pelo outbox. Um schema por contexto. |
| Mensageria | RabbitMQ 4 com `RabbitMQ.Client` 7 | Fila de trabalho com ack manual, publisher confirm, TTL e dead-letter nativos: o retry e a DLQ saem da própria topologia, sem plugin. O cliente direto deixa cada garantia visível no código. |
| Tempo real | Server-Sent Events, com fallback para consulta a cada 3 segundos | O fluxo é só do servidor para o navegador e passa pelo Nginx como HTTP comum. |
| Login | JWT com refresh token rotativo em cookie | Token de acesso fora do armazenamento do navegador; o refresh fica fora do alcance de script. |
| Frontend | React 19, Vite, TypeScript estrito, React Router | Aplicação autenticada, sem renderização no servidor. |
| Dados no frontend | TanStack Query | Cache e revalidação das consultas, atualizadas pelos eventos do SSE. |
| Formulários | React Hook Form com Zod | Validação no navegador com as mesmas regras e mensagens da API. |
| Estilização | CSS Modules sobre variáveis CSS e ícones lucide-react | Estilo com escopo por componente, tema claro e escuro pelas variáveis, sem biblioteca de componentes. |
| Contrato no frontend | openapi-typescript | Tipos gerados do OpenAPI da própria API. |
| Infraestrutura | Docker Compose e Nginx | Um comando sobe tudo, com healthchecks e ordem de subida. O Nginx serve o frontend e faz o proxy de `/api` na mesma origem: cookie primário e sem CORS. |
| Administração do banco | Adminer | Leve, um contêiner só. |
| Observabilidade | OpenTelemetry com Aspire Dashboard | Traces, métricas e logs por OTLP, num painel só. O traceparent viaja no outbox e nos headers da mensagem. |
| IA | Claude API pelo SDK oficial `Anthropic` para C#, com tool calling, modelo `claude-haiku-5-5` | SDK oficial em C# e ferramentas com schema estrito: o modelo escolhe a consulta, e o servidor executa só leitura, na conta do token. Haiku 5.5 por padrão: na validação com a chave real, acertou o mesmo que Sonnet e Opus, com menor tempo e custo. Modelo configurável. |
| Testes do backend | xUnit, Shouldly, NetArchTest, Testcontainers e Verify | Unidade, arquitetura, integração com Postgres e RabbitMQ reais e descartáveis, e golden tests. |
| Testes do frontend | Vitest, Testing Library, MSW e Playwright | Componentes contra a API simulada e ponta a ponta contra o compose. |
| Qualidade | `.editorconfig` com warnings como erro; ESLint com `eslint-plugin-boundaries` e Prettier | O build do backend e o lint do frontend falham com qualquer aviso. |
| Pipeline | Azure Pipelines | O mesmo gate da máquina, mais o ponta a ponta com o compose. |

---

## Requisitos e onde ver

| requisito | onde |
|---|---|
| `POST /orders`, `GET /orders`, `GET /orders/{id}` | `backend/src/Pedidos.Api/Endpoints/PedidosEndpoints.cs`; contrato em `docs/API.md` |
| Pedido com `id`, `cliente`, `produto`, `valor`, `status` e `data_criacao` | resposta das três rotas; agregado em `backend/src/Pedidos.Domain/Pedidos` |
| Pendente → Processando → Finalizado, com 5 segundos | agregado `Pedido` e caso de uso `ProcessarPedido`; espera em `PROCESSAMENTO_ESPERA_SEGUNDOS` |
| Mensagem com CorrelationId = OrderId e EventType = OrderCreated | propriedades AMQP `correlation_id` (id do pedido) e `type` (`OrderCreated`); no corpo, `correlation_id` e `event_type`; `docs/API.md` ("Mensagens na fila") |
| Consumidor idempotente | três travas, ver "Mensageria e confiabilidade" |
| Health checks de API, banco e mensageria | `/api/health/live` e `/api/health/ready`, com o estado do `postgres` e do `rabbitmq` no corpo; worker por batimento |
| Tabela responsiva, formulário, detalhe e feedback de status | telas **Pedidos**, **Novo pedido** e o painel do pedido; aviso e selo de status |
| Subida orquestrada com um comando | `docker-compose.yml` |
| Variáveis sensíveis fora do código | `.env` (fora do git), a partir de `.env.example` |
| Migrations automáticas | serviço `migrator` (`backend/src/Pedidos.Migrator`) |
| Healthchecks na orquestração | `healthcheck` e `depends_on` com condição no `docker-compose.yml` |

---

## Bônus

| bônus | situação | onde ver |
|---|---|---|
| Outbox Pattern | feito | tabela `plataforma.outbox_mensagens`, interceptor em `backend/src/Pedidos.Infrastructure/Persistencia/Interceptors`, publicador em `backend/src/Pedidos.Infrastructure/Mensageria`; no Adminer, `enviada_em` preenchida a cada pedido |
| Histórico de status | feito | `GET /orders/{id}` com `historico`; painel do pedido na tela; tabela `pedidos.historico_status_pedido` |
| Status em tempo real com fallback | feito | `GET /orders/stream` (SSE); a tela atualiza sozinha e, sem o stream, consulta a cada 3 segundos com aviso (passo 7 do roteiro) |
| Testes de integração com dependências reais, isoladas e descartáveis | feito | `backend/tests/Pedidos.IntegrationTests`, com Postgres e RabbitMQ do Testcontainers |
| Tracing ponta a ponta | feito | Aspire Dashboard, um trace do `POST orders` ao Finalizado passando pela fila (passo 5 do roteiro) |
| Golden tests | feito | `backend/tests/Pedidos.GoldenTests`, arquivos `*.verified.json` e `*.verified.txt` |
| Módulo de IA com LLM | feito, validado com a chave real | **assistente** flutuante e `POST /analytics/ask`; ligar com `ANTHROPIC_API_KEY` (ver "Módulo de perguntas") |

---

## Testes

Pré-requisitos: SDK do .NET 10, Node 22.12 ou mais novo e Docker ligado (integração e golden sobem os
próprios contêineres e nunca usam os do compose).

```bash
npm --prefix frontend install
npm run verify
```

O `npm run verify` roda, em ordem e sem parar no primeiro erro: build do backend sem warnings, testes
de arquitetura, unidade, integração e golden, lint, checagem de tipos, testes e build do frontend. No
fim imprime "Gate verde." ou os passos que falharam.

| tipo | ferramenta | o que cobre | testes |
|---|---|---|---|
| Domínio | xUnit e Shouldly | transições válidas, inválidas e repetidas, eventos, objetos de valor | 125 |
| Aplicação | xUnit com repositórios e relógio falsos | casos de uso, pedido por nome ou por id, ferramentas e laço da IA com o modelo falso | 369 |
| Arquitetura | NetArchTest | direção das dependências e isolamento entre contextos | 35 |
| Integração | Testcontainers com Postgres e RabbitMQ reais | outbox na mesma transação, mensagem com CorrelationId e EventType, Pendente → Processando → Finalizado, mensagem duplicada, worker interrompido na espera, retry até a DLQ, idempotência da API, isolamento pela API, pelo RLS e pelo pool de conexões, login, refresh token, health checks com o broker fora, SSE e telemetria | 423 |
| Golden | Verify | respostas JSON da API, histórico com as três mensagens publicadas, evento do stream e fluxo da IA com o modelo falso | 15 |
| Frontend | Vitest, Testing Library e MSW | regras de status, schemas, formatadores, cliente HTTP com renovação do token, SSE e fallback, telas e componentes | 391 |
| Ponta a ponta | Playwright | cadastro, login, pedido até Finalizado com aviso e histórico, segunda conta sem ver o pedido; em 1440 px e em 390 px | 2 |

Contagens da execução de 17/12/2026, com o gate verde. Nos testes da mensageria nada espera o tempo de
verdade: o worker roda com um relógio falso, e as filas de retry do broker de teste esperam
milissegundos.

Ponta a ponta, com o ambiente do compose de pé:

```bash
npm --prefix frontend exec -- playwright install chromium
docker compose up --build --wait
npm run e2e
```

A suíte cria as próprias contas (`e2e-…@pedidos.test`) e roda contra http://localhost:8080
(`E2E_BASE_URL` muda o endereço). O relatório fica em `frontend/playwright-report` e, quando um teste
falha, o trace fica em `frontend/test-results`. O módulo de perguntas fica de fora, para nenhum teste
chamar a Claude API.

### Pipeline

`azure-pipelines.yml` roda em pull request para a `main` e em push na `main`: primeiro o
`npm run verify`; se passar, sobe o compose a partir do `.env.example`, roda o ponta a ponta e guarda o
relatório e os logs como artefatos em caso de falha. O arquivo está no repositório e precisa ser ligado
uma vez no Azure DevOps (Pipelines, novo pipeline apontando para o `azure-pipelines.yml`, com uma
conexão de serviço com o GitHub). Até essa ligação, o gate roda pelo `npm run verify`.

---

## Decisões e limitações conhecidas

- O pedido não é editado nem excluído: depois de criado, só o worker muda o status. Clientes e
  produtos podem ser alterados e excluídos; cadastro com pedido não é excluído (409).
- Cliente e produto do pedido entram por nome ou por id. Por id, o pedido usa o cadastro escolhido.
  Pelo nome, a API sempre cadastra um novo na mesma transação, mesmo que já exista outro com o mesmo
  nome.
- `GET /orders` devolve um array de pedidos. A paginação é opcional por query, com os
  totais em `X-Total-Count`, `X-Pagina` e `X-Tamanho`; sem parâmetros, vêm os 100 mais recentes.
- Mensagem na DLQ não é reprocessada sozinha: o caminho é publicá-la de novo na exchange `pedidos`
  (`docs/RABBITMQ.md`), e o consumidor idempotente a reconhece.
- Os avisos de status são só de tela. Se o broker reinicia, um aviso publicado antes de a fila da API
  ser recriada se perde, e a tela acerta o status na consulta seguinte.
- Os pedidos de demonstração nascem Finalizado e não passam pelo outbox nem pelo worker.
- O assistente responde só o que as seis ferramentas cobrem. Pergunta fora disso (lucro, forma de
  pagamento) recebe a resposta de que o dado não está disponível, sem número.
- O Nginx resolve o endereço da API na subida. Depois de recriar só a API (`docker compose up -d api`),
  reiniciar também o frontend (`docker compose restart frontend`).
- O pipeline ainda precisa ser ligado no Azure DevOps (ver "Pipeline").
- Os valores do `.env.example` são de desenvolvimento local. Fora da própria máquina, trocar todas as
  senhas e a `JWT_SIGNING_KEY`.

---

## Estrutura e documentação

```
docker-compose.yml   .env.example   azure-pipelines.yml   package.json (scripts do gate)
backend/
  Pedidos.sln
  src/
    Pedidos.Domain/          agregados e objetos de valor, um diretório por contexto
    Pedidos.Application/     casos de uso e portas (repositórios, fila, IA)
    Pedidos.Infrastructure/  EF Core, migrations, RabbitMQ, identidade, Claude API, OpenTelemetry
    Pedidos.Api/             endpoints, middlewares, tempo real
    Pedidos.Worker/          host do worker e healthcheck por batimento
    Pedidos.Migrator/        aplica as migrations, semeia as contas de demonstração e termina
  tests/                     Domain, Application, Architecture, Integration e Golden
frontend/
  src/app/                   rotas e provedores
  src/features/              auth, pedidos, clientes, produtos, analises
  src/shared/                ui, api, model, lib, hooks, styles
  e2e/                       Playwright
infra/
  postgres/init/             criação dos usuários do banco
  nginx/                     proxy de /api, SSE sem buffer, headers de segurança
scripts/                     gate (verify), API fora do compose
docs/                        documentação
```

| documento | conteúdo |
|---|---|
| `docs/API.md` | contrato da API: rotas, formatos, erros, login, idempotência, tempo real, perguntas e mensagens |
| `docs/ARQUITETURA.md` | decisões, DDD, modelo de dados, isolamento, mensageria, worker, observabilidade e testes |
| `docs/RABBITMQ.md` | topologia, retry, DLQ e como ver tudo no painel |
| `docs/CLAUDE-API.md` | integração com a Claude API, perfil por modelo e a validação com a chave real |
| `CLAUDE.md` | regras de trabalho do projeto |
