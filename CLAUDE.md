# CLAUDE.md — Gestão de Pedidos

Leia este arquivo **integralmente** antes de qualquer ação. Ele é normativo: onde ele contradiz um
hábito, um exemplo antigo do código ou a sua intuição, **ele vence**. As regras que valem para
qualquer projeto estão em `docs/GUIA-DE-ENGENHARIA.md` (citado aqui como "guia §n"); este arquivo
diz o que é **deste** projeto. Onde o guia e este arquivo tratam do mesmo assunto, vale este arquivo.
O guia e o enunciado (`docs/DESAFIO.md`) são arquivos locais de trabalho: ficam na pasta e fora do
versionamento.

Sistema de gestão de pedidos, entregue como desafio técnico: cria, lista e detalha pedidos, publica
uma mensagem a cada pedido criado, e um worker processa o pedido e muda o status. O enunciado está
em `docs/DESAFIO.md` e **vence qualquer outro documento**. O contrato está em `docs/API.md`, a
arquitetura em `docs/ARQUITETURA.md`, e as integrações em `docs/RABBITMQ.md` e `docs/CLAUDE-API.md`.

---

## 0. Regras críticas (nunca violar)

**NÃO FAZER COMMIT. NÃO FAZER PUSH. NÃO ABRIR NEM FECHAR PULL REQUEST.**

Commit, push e pull request são sempre do dono do repositório (decisão de 15/12/2026). Você cria a
branch da fase (§15), implementa, roda o gate, entrega os comandos de commit e para.

Não existe produção. O banco e o broker são os do `docker-compose.yml`, locais e descartáveis: neles
você aplica migration, semeia dado e roda teste.

Além disso:

- **O enunciado manda.** Nada do que este projeto acrescenta pode mudar o que `docs/DESAFIO.md`
  descreve: os três endpoints, os seis atributos do pedido, os três status e a ordem deles, a
  mensagem com `CorrelationId` e `EventType`, os 5 segundos do worker, os health checks. Se uma
  tarefa exigir contrariar o enunciado, pare e avise.
- Segredo (`JWT_SIGNING_KEY`, senhas do Postgres e do RabbitMQ, `ANTHROPIC_API_KEY`) nunca vai para
  código versionado, log, teste, mensagem de commit nem para o frontend. Só o nome da variável é
  citado. O `.env` nunca é versionado; o `.env.example` só leva valor de desenvolvimento local.
- O `conta_id` sai só do token. Nunca do corpo, da rota ou da query.
- Sem fallback silencioso: falha de sessão ou de permissão retorna erro explícito.
- Nenhuma dependência com licença comercial: MediatR, MassTransit 9 e FluentAssertions 8 estão
  recusadas.
- Nenhum documento de plano, fase ou roteiro entra no repositório. O que orienta o trabalho são
  este arquivo, `docs/` e as skills.
- Teste nunca chama a Claude API de verdade. Usa o modelo falso com roteiro fixo.

---

## 1. Regra de ouro I: as skills são lei

Para TODA implementação, edição, correção ou auditoria, as skills do projeto DEVEM ser usadas. Sem
exceção, e "é pequeno" não é exceção (guia §4).

| Skill | Quando |
|---|---|
| **`backend-engineer`** | Qualquer mudança em `backend/`, `infra/postgres/` e `docker-compose.yml` |
| **`frontend-design-engineer`** | Qualquer mudança em `frontend/` e `infra/nginx/` |
| **`regression-gate`** | Depois de qualquer mudança de código, em qualquer frente, e antes de dizer que algo está pronto ou de entregar os comandos de commit |

A ordem é fixa: a skill da frente executa, a `regression-gate` fecha. Se uma skill não puder ser
usada, diga isso na resposta.

---

## 2. Regra de ouro II: o padrão já existe

Antes de criar qualquer coisa, procure a que já existe (guia §3.3). Ordem de consulta:

1. `docs/DESAFIO.md`: o enunciado.
2. `docs/API.md`: rotas, formatos, login, idempotência, tempo real, perguntas e mensagens.
3. `docs/ARQUITETURA.md`: decisões, DDD, modelo de dados, isolamento, mensageria, worker, testes.
4. O módulo de referência: no backend, o contexto **Pedidos** (`backend/src/*/Pedidos/`,
   `backend/src/Pedidos.Api/Endpoints/PedidosEndpoints.cs` e os testes em `backend/tests/*/Pedidos/`);
   para um cadastro simples, o contexto **Clientes**. No frontend, `frontend/src/features/pedidos/`; enquanto não
   existe, `frontend/src/app/` e `frontend/src/shared/lib/formatadores.ts`.
5. O compartilhado: `backend/src/Pedidos.Domain/Comum`, `backend/src/Pedidos.Application/Comum`,
   `frontend/src/shared/`.
6. `docs/RABBITMQ.md` e `docs/CLAUDE-API.md`.

Código local duplicando algo compartilhado é defeito. Mexeu em algo compartilhado? Confira, no mesmo
trabalho, tudo que já usava aquilo.

### 2.1 Especificação antes do código

As seções de `docs/API.md` foram revisadas com o dono em 15/12/2026 e valem como especificação.
Antes de implementar um módulo, releia a seção dele e a parte correspondente de
`docs/ARQUITETURA.md`. O que não estiver coberto: escolha a opção mais simples que respeite este
arquivo, aplique, e registre no documento certo marcada como "decidido por padrão", com a
alternativa ao lado. Vão sempre ao dono: mudança no que o enunciado descreve, segurança, dado
pessoal, dependência nova de peso e nome de tabela ou de rota.

---

## 3. Stack

- **Repositório**: monorepo com duas frentes lado a lado, `backend/` (solução `Pedidos.sln`) e
  `frontend/`. A raiz guarda só o que é das duas: compose, `docs/`, `scripts/`, `infra/`. GitHub
  (`Fr-vinicius/gestao-de-pedidos`, público): `main` protegida, um pull request por fase, merge por
  merge commit. Os cards das fases ficam no Azure Boards (`projetos-ederson/gestao-de-pedidos`).
- **Back**: .NET 10 (`net10.0`, LTS), ASP.NET Core com Minimal APIs agrupadas por contexto
  (`MapGroup`). Handlers simples injetados, um por caso de uso. Validação nativa de Minimal APIs
  mais as invariantes no domínio. Erros em ProblemDetails (RFC 9457).
- **Banco**: PostgreSQL com EF Core e Npgsql. Migrations do EF Core aplicadas pelo
  `Pedidos.Migrator` na subida. Row Level Security por conta.
- **Mensageria**: RabbitMQ com `RabbitMQ.Client` direto, outbox na mesma transação, retry com
  espera crescente e dead-letter. `docs/RABBITMQ.md`.
- **Tempo real**: Server-Sent Events com fallback para polling.
- **Login**: próprio. JWT de 15 minutos em memória no navegador, refresh token rotativo em cookie
  `HttpOnly`, `PasswordHasher` do ASP.NET Core Identity.
- **IA**: Claude API pelo SDK oficial `Anthropic` para C#, com tool calling. `docs/CLAUDE-API.md`.
- **Front**: React 19, Vite, TypeScript estrito, React Router, TanStack Query, React Hook Form com
  Zod, CSS Modules sobre variáveis CSS, lucide-react. Tipos da API gerados com openapi-typescript.
  Sem biblioteca de componentes.
- **Observabilidade**: OpenTelemetry (traces, métricas e logs) exportando por OTLP para o Aspire
  Dashboard.
- **Testes**: xUnit com Shouldly; NetArchTest para arquitetura; Testcontainers com Postgres e
  RabbitMQ reais para integração; Verify para golden tests; Vitest, Testing Library e MSW no front;
  Playwright ponta a ponta.
- **Lint e formato**: `.editorconfig` e warnings como erro no back; ESLint (com
  `eslint-plugin-boundaries`) e Prettier no front.
- **Onde roda**: `docker compose up --build` sobe API, worker, migrator, frontend (Nginx), Postgres,
  RabbitMQ, Adminer e Aspire Dashboard.
- **Recusado** (15/12/2026): Next.js, Controllers, MediatR, MassTransit, FluentAssertions, Dapper,
  Kafka, Redis Streams, SignalR, Jaeger, modelo gerando SQL, biblioteca de componentes pronta,
  repositório genérico, envelope de resposta com campo de sucesso.

---

## 4. Arquitetura obrigatória

DDD com seis projetos e uma pasta por contexto delimitado (Pedidos, Catálogo, Clientes, Identidade,
Análises). Dependência sempre para dentro:

```
Api, Worker, Migrator  →  Infrastructure  →  Application  →  Domain
```

Regras conferidas por `npm run arch:check` (`backend/tests/Pedidos.ArchitectureTests`):

1. `Pedidos.Domain` não referencia nenhum outro projeto nem pacote externo (EF Core, ASP.NET,
   RabbitMQ, Npgsql).
2. `Pedidos.Application` não referencia `Infrastructure`, `Api` nem `Worker`, nem EF Core, RabbitMQ
   ou Npgsql. Portas (fila, IA, `ContaAtual`, repositórios) são interfaces aqui.
3. `Api` e `Worker` não usam o `DbContext` nem o EF Core direto. Só casos de uso.
4. Um contexto não usa classes internas de outro. Só Identidade usa as tabelas de identidade.
5. Agregados se referenciam só por id. Nada altera o status do pedido fora do agregado `Pedido`.
6. No domínio, um contexto não depende de outro: o que cruza contextos mora em `Comum`.
7. `Pedidos.Domain` e `Pedidos.Application` não declaram classe de exceção (§9, "Falhas").
8. Na `Api`, só o conversor de erros olha o `TipoDeErro`, e nenhum endpoint monta resposta de erro
   (§9, "Falhas").
9. Na aplicação, Clientes e Catálogo não dependem um do outro.

No frontend, funcionalidades com camadas leves (`api`, `model`, `hooks`, `components`) e um
`shared/` global, conferidas pelo `eslint-plugin-boundaries` no `npm run lint`: componente nunca
chama `api/` nem `fetch`; `model` não importa React; `shared/` nunca importa de `features/`; uma
funcionalidade só usa outra pelo `index.ts` dela.

CQRS leve: comando passa pelo agregado; consulta lê direto em DTO com `AsNoTracking`.

**Multi-conta.** Todo dado de negócio pertence a uma conta. São três camadas, e qualquer uma sozinha
já impede vazamento: query filter global e interceptor na aplicação, chaves estrangeiras compostas
com `conta_id` no modelo, e RLS com `FORCE ROW LEVEL SECURITY` no banco. Recurso de outra conta
responde **404**, nunca 403.

---

## 5. Estrutura de pastas

```
CLAUDE.md  README.md  .editorconfig
package.json              scripts do gate (não há dependência na raiz)
docker-compose.yml  .env.example
azure-pipelines.yml       o gate e o ponta a ponta em pull request para a main
docs/                     API, ARQUITETURA, RABBITMQ, CLAUDE-API (DESAFIO e GUIA-DE-ENGENHARIA: locais, fora do git)
scripts/                  verify.mjs, dotnet-test.mjs, changed-files.mjs, api-dev.mjs
infra/postgres/init/      criação dos usuários do banco
infra/nginx/              proxy de /api, SSE sem buffer, headers de segurança
backend/
  Pedidos.sln  Directory.Build.props  global.json
  .config/dotnet-tools.json   ferramenta local dotnet-ef (rodar `dotnet tool restore` uma vez)
  src/
    Pedidos.Domain/         Comum, Identidade, Clientes, Catalogo, Pedidos
    Pedidos.Application/    Comum (portas), Identidade, Clientes, Catalogo, Pedidos, Analises
    Pedidos.Infrastructure/ Persistencia, Mensageria, Identidade, IA, Observabilidade
    Pedidos.Api/            Endpoints (um arquivo por grupo e uma pasta com os Request e Response dele; Validacao, Listas e Formato são de todos), Middlewares, TempoReal
    Pedidos.Worker/         host do worker e healthcheck por batimento (o consumidor fica em Infrastructure/Mensageria)
    Pedidos.Migrator/       aplica as migrations, semeia as contas de demonstração (SEED_DEMO) e termina
  tests/
    Pedidos.Domain.Tests  Pedidos.Application.Tests  Pedidos.ArchitectureTests
    Pedidos.IntegrationTests  Pedidos.GoldenTests
frontend/
  src/app/                providers e rotas
  src/shared/             ui, model, lib, api, hooks, styles, testes (servidor MSW)
  public/                 tema.js (aplica o tema antes do primeiro desenho)
  src/features/           auth, pedidos, clientes, produtos, analises (api, model, hooks, components, index.ts)
  e2e/                    Playwright
.claude/skills/           regression-gate, backend-engineer, frontend-design-engineer
```

---

## 6. Padrão de rotas e respostas

Convenções do guia §8, com o que é deste projeto (`docs/API.md`, "Convenções"):

- Rotas em inglês e JSON em `snake_case` com os nomes do enunciado (`cliente`, `produto`, `valor`,
  `status`, `data_criacao`). Status com a grafia exata: `Pendente`, `Processando`, `Finalizado`.
- Datas em ISO 8601 UTC. Dinheiro como número com duas casas (`numeric(12,2)` no banco).
- Listas devolvem **array**. Paginação opcional por query, totais em `X-Total-Count`, `X-Pagina` e
  `X-Tamanho`.
- Erro sempre em ProblemDetails com `trace_id`. Validação com `errors` por campo, nos nomes do JSON.
  O tratador central fica em `backend/src/Pedidos.Api/Middlewares`. Nenhum endpoint monta erro à mão nem
  escolhe o status de um erro: o status sai do tipo do erro (§9, "Falhas").
- Pedido não tem edição nem exclusão. Cliente e produto têm edição e exclusão; cadastro com pedido
  não é excluído (409). Um pedido tem um produto só. Decisões do dono em 16/12/2026.
- Todo POST que cria (`/orders`, `/customers`, `/products`) exige `Idempotency-Key`.
- Cada endpoint tem `Request` e `Response` próprios, em records. A entidade nunca sai pela API.
- Tudo autenticado, menos `/auth/register`, `/auth/login`, `/auth/refresh` e `/health/*`.

Toda rota nova ou alterada segue a lista do guia §8.3 e muda o `docs/API.md` junto.

---

## 7. Mensageria

As regras de confiabilidade estão em `docs/ARQUITETURA.md` ("Mensageria", "Idempotência", "Worker")
e a referência do broker em `docs/RABBITMQ.md`. O que nunca muda:

- A mensagem nasce no outbox, na **mesma transação** do pedido. Nunca se publica direto.
- O interceptor de eventos recolhe de qualquer agregado (`IAgregadoComEventos`) e não cita nenhum pelo
  nome. Evento de domínio novo ganha a mensagem de integração no mesmo trabalho; sem ela, a gravação falha.
- `correlation_id` = id do pedido e `type`/`event_type` = `OrderCreated`, nas propriedades AMQP e no
  corpo.
- Consumidor idempotente pelas três travas: `mensagens_processadas`, transição repetida reconhecida
  pelo agregado e `UNIQUE (pedido_id, status_novo)`.
- A mensagem só é registrada como processada **na transação que grava o Finalizado**.
- Ack manual, sempre depois do commit. Erro vai para o retry (5 s, 15 s, 45 s) e, depois de 3
  tentativas, para a DLQ. Mensagem nunca se perde.
- A regra de processamento fica no caso de uso `ProcessarPedido`, não no consumidor.
- O tempo vem do `TimeProvider` injetado, inclusive a espera de 5 segundos.

---

## 8. Banco e migration

Objetivos na ordem do guia §10: confiabilidade, rastreabilidade, desempenho. Tabelas e colunas em
português, `snake_case`, conforme `docs/ARQUITETURA.md` ("Modelo de dados"). Datas em `timestamptz`
(UTC), ids em `uuid` v7 gerado na aplicação (`Guid.CreateVersion7()`).

**Nada em `public`** (guia §10.1). Toda tabela nasce com schema explícito, inclusive a de histórico
de migrations do EF Core:

| Schema | O que guarda |
|---|---|
| `identidade` | contas, usuários e refresh tokens |
| `clientes` | clientes |
| `catalogo` | produtos |
| `pedidos` | pedidos e histórico de status |
| `plataforma` | chaves de idempotência, outbox, mensagens processadas e histórico de migrations |

Schemas definidos em 16/12/2026. Não se cria schema novo sem combinar com o dono. As migrations
criam os schemas e dão `USAGE` a `pedidos_app` (nos cinco) e a `pedidos_outbox` (só `plataforma`).

Três usuários de banco, com nomes fixos: `pedidos_owner` (dono das tabelas, só o Migrator usa),
`pedidos_app` (API e worker, sem `BYPASSRLS`) e `pedidos_outbox` (publicador, só `outbox_mensagens`).
Só as senhas vêm do `.env`.

Migration: gerada de dentro de `backend/` com `dotnet ef migrations add <Nome> --project
src/Pedidos.Infrastructure --startup-project src/Pedidos.Migrator` (antes, `dotnet tool restore`), revisada
à mão, forward-only. O SQL
escrito à mão fica num arquivo parcial `<Nome>.Manual.cs`, separado do que a ferramenta gera. Políticas de RLS e GRANTs
entram na própria migration, em SQL. Migration que já está em commit não se edita: cria-se outra.
Quem aplica é o serviço `migrator` do compose.

---

## 9. Regras gerais de código

- **Idioma.** Domínio e casos de uso em português (`Pedido`, `StatusDoPedido`,
  `IniciarProcessamento()`, `CriarPedidoHandler`), porque o enunciado define os termos em português.
  Termos técnicos de framework em inglês (`Repository`, `Handler`, `DbContext`, `Middleware`,
  `Request`, `Response`). No frontend, o modelo segue o domínio (`Pedido`, `StatusDoPedido`) e o
  resto segue o ecossistema (`usePedidos`, `Button`). Nomes seguem o glossário de
  `docs/ARQUITETURA.md` ("Linguagem ubíqua").
- Nenhuma regra de negócio fora do domínio e dos casos de uso.
- **Falhas: um padrão só** (decisão do dono, 16/12/2026). Falha esperada é sempre `Resultado` com
  `ErroDeDominio`, do domínio até o endpoint: validação, regra de negócio, não encontrado, conflito e
  sessão inválida. Ninguém lança exceção nem usa `try/catch` para essas situações. Exceção fica para
  defeito de programação e falha de infraestrutura (banco, broker, provedor), e sobe até o tratador
  central.
  - Todo `ErroDeDominio` tem um `TipoDeErro`, e **só o tipo decide a resposta**: `Validacao` 400,
    `NaoAutorizado` 401, `NaoEncontrado` 404, `Conflito` 409, `RegraDeNegocio` 422, `Indisponivel` 503
    (serviço externo sem resposta, como o provedor de IA). Essa conversão
    existe em um lugar só, em `backend/src/Pedidos.Api/Middlewares`.
  - Erro novo nasce em `ErrosDe<Tipo>.cs`, ao lado do tipo dono dele, com código estável no formato
    `contexto.motivo` e mensagem em uma frase, e entra em `TiposDeErroTests` (domínio) ou em
    `ErrosDaAplicacaoTests` (aplicação).
  - Quem recebe um `Resultado` confere antes de usar o valor. Nunca se ignora um `Resultado`.
- Comentário explica o porquê e o custo da decisão, nunca o quê.
- C#: `Nullable` ligado, warnings como erro, records imutáveis para Request, Response e objetos de
  valor, ids tipados. TypeScript: `strict`, sem `any`, dado externo entra como `unknown`.
- Faça o que foi pedido. Sem código morto, sem TODO, sem abstração para um uso só.
- Teto de 400 linhas por arquivo de código. Ficam de fora os testes e o que a ferramenta de migration
  gera (`*.Designer.cs` e o snapshot do modelo).

---

## 10. Texto de interface

Valem o guia §16 e o tom de voz de
`.claude/skills/frontend-design-engineer/references/project-design-system.md`: direto, objetivo e
impessoal. Sem "você", "seu", "nós". Botão no infinitivo com objeto ("Criar pedido"), sucesso no
particípio ("Pedido criado"), carregamento no gerúndio ("Criando…"), erro dizendo o que houve e como
corrigir em uma frase. Sem exclamação, emoji, gíria ou adjetivo de efeito. Números e datas sempre em
pt-BR, por um formatador só.

---

## 11. Segurança: checklist antes de qualquer entrega

- [ ] Nenhum segredo em código, log, teste ou commit. `.env` fora do git.
- [ ] `conta_id` só do token. Query filter, interceptor e RLS cobrindo a tabela nova.
- [ ] Recurso de outra conta responde 404. Há teste com duas contas.
- [ ] Senha só em hash. Erro de login genérico. Log sem senha, sem token, com e-mail mascarado.
- [ ] Refresh token só em cookie `HttpOnly`, `Secure`, `SameSite=Strict`, com hash no banco.
- [ ] Access token só em memória no frontend. Nada em `localStorage`.
- [ ] Rota nova tem rate limit quando é pública ou cara (login, cadastro, perguntas).
- [ ] Ferramenta de IA só lê, recebe a conta do servidor e corta limites no servidor.
- [ ] Erro sem stack trace fora do desenvolvimento.

---

## 12. Gate e definição de pronto

```bash
npm run verify
```

Roda, em ordem, e continua mesmo se um passo falhar: `back:build` (sem warnings), `arch:check`,
`back:test` (unidade), `back:test:integration` (integração e golden; precisa do Docker ligado),
`front:lint`, `front:typecheck`, `front:test`, `front:build`.

Auxiliares: `npm run changes` (retrato do diff), `npm run verify:compose`
(`docker compose up --build --wait`, o ambiente inteiro saudável), `npm run e2e` (Playwright, com o
compose de pé), `npm run compose:down`.

Quem conduz o gate é a skill `regression-gate` (guia §19). Pronto significa a lista do guia §22.3,
mais: nenhum endpoint sem teste; `npm run verify:compose` verde quando a fase mexe em infraestrutura,
migration, worker ou Dockerfile; e interface validada no navegador real.

---

## 13. Validação no navegador: obrigatória

Guia §17.4. Toda mudança de tela é aberta no navegador e exercitada (clicar, digitar, enviar, abrir
painel, redimensionar) em 390px, 768px e 1440px, nos dois temas. O ambiente é o do compose
(`http://localhost:8080`) ou o Vite (`http://localhost:5173`, com a API em `http://localhost:5080`).
Use as contas de demonstração do `.env`. Se o navegador não puder ser aberto, a frase é "não validei".

---

## 14. Ambiente de desenvolvimento

- Preparação: copiar `.env.example` para `.env`. Subida: `docker compose up --build`.
- Endereços: frontend `http://localhost:8080`, Adminer `http://localhost:8081`, painel do RabbitMQ
  `http://localhost:15672`, Aspire Dashboard `http://localhost:18888`.
- Fora do compose: API em `http://localhost:5080` (`npm run back:dev`, que lê o `.env` e usa o Postgres e o
  RabbitMQ do compose pelas portas publicadas), Vite em `http://localhost:5173` com proxy de `/api`. Estão em
  `.claude/launch.json`.
- Você sobe e derruba só o que você mesmo subiu. Arquivo temporário é apagado antes de encerrar.
- Testes de integração criam os próprios contêineres (Testcontainers). Nunca apontam para o banco
  do compose.

---

## 15. Disciplina de escopo

O trabalho anda em fases, uma branch por fase, na ordem abaixo (cada uma tem um card no Azure
Boards). A fase seguinte começa depois do commit e do pull request da anterior. Você cria a branch
a partir da `main` atualizada.

`chore/base-do-projeto` → `feat/dominio` → `feat/persistencia` → `chore/estrutura-backend-frontend`
(solução, `src/` e `tests/` dentro de `backend/`; decisão do dono em 16/12/2026) → `feat/identidade` →
`feat/clientes-produtos` → `feat/pedidos-api` → `feat/mensageria-worker` → `feat/tempo-real` →
`feat/frontend-base` → `feat/frontend-pedidos` → `feat/frontend-cadastros` →
`feat/observabilidade` → `test/golden-integracao` → `feat/ia-perguntas` → `test/e2e-playwright` →
`ci/azure-pipelines` → `docs/readme-entrega`

Dentro de uma fase, a ordem com dependência é: domínio, aplicação, infraestrutura (com a migration),
API ou worker, contrato em `docs/API.md`, frontend. Nada entra numa fase que pertença a outra.

---

## 16. Template de execução [PADRAO_V1]

```
[PADRAO_V1]
Tarefa:
Escopo:
Restrições:
Saída obrigatória:
Validação obrigatória:
Não fazer:
```

Resposta: `Status` | `Arquivos alterados` | `Contratos e comportamento` | `Validação executada` |
`Pendências` | `Commits`. Pergunta direta se responde sem executar; pedido de implementação se
executa pelas skills; "não edite" é só análise.

---

## 17. Commits

Ação do dono. Pequenos, um assunto por commit, caminhos explícitos, Conventional Commits em
português (guia §22.1). O histórico conta a construção do projeto. Escopos: `dominio`, `aplicacao`,
`infra`, `api`, `worker`, `front`, `testes`, `docs`, `ci`. Formato dos comandos entregues:

```powershell
git add backend/src/Pedidos.Domain/Pedidos backend/tests/Pedidos.Domain.Tests/Pedidos
git commit -m "feat(dominio): agregado Pedido com a sequência de status"
```

