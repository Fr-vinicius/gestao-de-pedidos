# Gestão de Pedidos: contrato da API

## Situação deste documento

Cada seção abaixo foi definida e revisada com o dono do projeto antes da implementação (CLAUDE.md §2.1) e vale como especificação a partir da data da tabela. A coluna "Implementação" diz o que já está no ar. Mudança de contrato muda este documento no mesmo trabalho.

**Seções revisadas**

| Seção | Revisada em | Implementação |
|---|---|---|
| Convenções | 15/12/2026 | JSON em snake_case, ProblemDetails com `trace_id`, validação com `errors` por campo, autenticação, paginação das listas e OpenAPI em `/openapi/v1.json` (sem a interface de leitura) |
| Rotas | 16/12/2026 (exclusão de clientes e produtos) | `/health/live`, `/health/ready` (Postgres e RabbitMQ), `/auth`, `/customers`, `/products` e `/orders`, com `/orders/stream` |
| Exemplos de pedidos | 16/12/2026 (entrada do POST em texto ou por id); 17/12/2026 (texto sempre cadastra) | `POST /orders`, `GET /orders`, `GET /orders/{id}` e `GET /orders/summary`, com todas as regras; o detalhe está em "Decidido por padrão". A mensagem `OrderCreated` nasce no outbox e é publicada pelo publicador do outbox |
| Middlewares e filtros | 15/12/2026 | tratamento de erro, autenticação, `ContaAtual`, rate limit e idempotência |
| Login seguro | 15/12/2026 | as cinco rotas e todas as regras, e o seed das duas contas com clientes, produtos e pedidos |
| Clientes e produtos | 16/12/2026 (rotas e exclusão); 17/12/2026 (ordem das listas); o detalhe está em "Decidido por padrão" | as dez rotas, com busca, nome exato, ordem e paginação |
| Idempotência na API | 15/12/2026 | filtro aplicado aos três POSTs que criam, com o `Location` repetido no reenvio, e a limpeza das chaves vencidas pelo worker, de hora em hora |
| Tempo real | 15/12/2026; o detalhe está em "Decidido por padrão" | lado do servidor: `GET /orders/stream` com o evento `status`, keep-alive, fim pelo token vencido, limite de conexões e fila limitada por conexão. No navegador: leitura por `fetch` com o token, reconexão com espera crescente, aviso e consulta a cada 3 segundos enquanto o stream está fora |
| Perguntas sobre os pedidos | 15/12/2026; o detalhe está em "Decidido por padrão" | `POST /analytics/ask` com as seis ferramentas de leitura, o laço escrito à mão (8 rodadas de ferramenta, 20 segundos), o limite de 10 perguntas por minuto por usuário, o 503 sem a chave e `GET /analytics/ask/status` para o assistente saber antes da primeira pergunta. Testado com o modelo falso e com respostas gravadas da Claude API; validado com a chave real em 17/12/2026 nos três modelos aceitos (`docs/CLAUDE-API.md`, "O que validar na prática") |
| Mensagens na fila | 15/12/2026 | `OrderCreated` e `OrderStatusChanged` publicadas pelo outbox com as propriedades e os headers abaixo; a `OrderCreated` é consumida pelo worker, com retry e DLQ. A `OrderStatusChanged` é consumida pela API, numa fila exclusiva de cada instância, e repassada por SSE |

Base: no navegador, `/api` (o Nginx remove o prefixo e repassa para a API, e o acrescenta de volta no `Location` das respostas). Direto na API, a raiz. JSON em tudo, menos em `GET /orders/stream` (`text/event-stream`).

Os três endpoints do enunciado são `POST /orders`, `GET /orders` e `GET /orders/{id}`. O pedido tem os atributos `id`, `cliente`, `produto`, `valor`, `status` e `data_criacao`. Todo o resto deste contrato é acréscimo.

---

## Convenções

- Minimal APIs, um grupo por contexto, com os endpoints em classes próprias por caso de uso.
- JSON em snake_case, como o enunciado (`data_criacao`).
- Datas em ISO 8601 UTC, com milissegundos e terminadas em `Z` (`2026-12-17T14:32:05.000Z`). Dinheiro como número com duas casas.
- Erros em ProblemDetails. Erro de validação com `errors` por campo, nos mesmos nomes do JSON.
- OpenAPI gerado pelo próprio .NET em `/openapi/v1.json`, só o documento, sem interface de leitura. O header `Idempotency-Key` aparece como obrigatório nos POSTs que criam.
- Todas as rotas exigem autenticação, menos `/auth/register`, `/auth/login`, `/auth/refresh` e `/health/*`.
- `GET /orders` devolve um array JSON com os pedidos da conta, como o enunciado descreve. A paginação é opcional por query (`pagina` e `tamanho`, com teto de 100), e os totais vão nos headers `X-Total-Count`, `X-Pagina` e `X-Tamanho`. Sem os parâmetros, a resposta traz os 100 pedidos mais recentes. As outras listas seguem o mesmo formato.

### Paginação das listas

Vale para toda lista da API. O corpo é sempre um array.

| query | faixa | padrão |
|---|---|---|
| `pagina` | 1 a 100000 | 1 |
| `tamanho` | 1 a 100 | 100 |

| header da resposta | valor |
|---|---|
| `X-Total-Count` | itens que a consulta encontrou, somando todas as páginas |
| `X-Pagina` | a página devolvida |
| `X-Tamanho` | o tamanho de página usado |

- Página depois da última devolve um array vazio, com o total nos headers.
- Valor fora da faixa responde 400 com `errors` em `pagina` ou `tamanho`: "Página inválida. Use um número de 1 a 100000." e "Tamanho inválido. Use um número de 1 a 100.".
- Valor que não é número responde 400 com "Requisição inválida. Conferir o formato do corpo enviado.".

Decidido por padrão:

| decisão | alternativa |
|---|---|
| Valor fora da faixa responde 400 | cortar no limite em silêncio |
| `pagina` vai até 100000 | sem limite de página |

---

## Rotas

| método | rota | descrição | respostas |
|---|---|---|---|
| POST | /orders | cria pedido com cliente e produto em texto ou por id (Idempotency-Key obrigatório) | 201, 400, 401, 404 (id de cliente ou de produto), 409, 422 |
| GET | /orders | lista os pedidos em array, com os filtros opcionais `pagina`, `tamanho`, `status`, `busca` e `ordem` (ex.: `data_criacao:desc`) | 200 |
| GET | /orders/{id} | detalhe com o histórico | 200, 404 |
| GET | /orders/summary | contagem por status para os cards | 200 |
| GET | /orders/stream | SSE com as mudanças de status da conta | 200 (text/event-stream), 401, 429 |
| GET | /customers | lista, com `busca` por nome, `nome` para o nome exato e `ordem` (ex.: `email:asc`) | 200, 400 |
| POST | /customers | cria (Idempotency-Key) | 201, 400, 409, 422 |
| GET | /customers/{id} | detalhe | 200, 404 |
| PUT | /customers/{id} | altera | 200, 400, 404 |
| DELETE | /customers/{id} | exclui; recusa cliente que tem pedido | 204, 404, 409 |
| GET | /products | lista, com `busca` por nome, `nome` para o nome exato e `ordem` (ex.: `preco:desc`) | 200, 400 |
| POST | /products | cria (Idempotency-Key) | 201, 400, 409, 422 |
| GET | /products/{id} | detalhe | 200, 404 |
| PUT | /products/{id} | altera | 200, 400, 404 |
| DELETE | /products/{id} | exclui; recusa produto que tem pedido | 204, 404, 409 |
| POST | /analytics/ask | pergunta sobre os pedidos | 200, 400, 401, 429, 503 |
| GET | /analytics/ask/status | se o módulo de perguntas está ligado | 200, 401 |
| GET | /health/live | o processo está de pé | 200 |
| GET | /health/ready | Postgres e RabbitMQ respondendo | 200, 503 |

`GET /health/ready` traz o resultado somado e o de cada dependência, só com o nome e o estado. A mensagem da falha fica fora, porque a rota é pública e a mensagem pode trazer o endereço do banco ou do broker. Com o banco fora do ar:

```json
{ "status": "Unhealthy", "verificacoes": [ { "nome": "postgres", "status": "Unhealthy" }, { "nome": "rabbitmq", "status": "Healthy" } ] }
```

---

Regras das rotas (decisões do dono em 16/12/2026):

- Pedido não tem edição nem exclusão. Depois de criado, só o status muda, e quem muda é o worker.
- Um pedido tem um cliente e um produto.
- Cliente e produto podem ser alterados e excluídos. Alterar não muda os pedidos já feitos, que guardam o nome e o preço do dia da venda.
- Cliente ou produto que tem pedido não é excluído: a resposta é 409, com "Cliente com pedidos não pode ser excluído." ou "Produto com pedidos não pode ser excluído."
- O status de todo erro sai do tipo do erro: validação 400, sessão inválida 401, não encontrado 404, conflito 409, regra de negócio 422, indisponível 503.

---

## Exemplos de pedidos

POST /orders

O corpo leva `cliente`, `produto` e `valor`, como o enunciado descreve o pedido. Cliente e produto aceitam duas formas, e cada um usa **exatamente uma**:

| forma | campos | quando |
|---|---|---|
| texto | `cliente`, `produto` | o nome de um cadastro novo. A API sempre cadastra, na mesma transação do pedido |
| id | `cliente_id`, `produto_id` | o cadastro já é conhecido |

```json
{ "cliente": "Maria Souza", "produto": "Curso de Excel", "valor": 249.90 }
```

```json
{ "cliente_id": "0193f6a3-...", "produto_id": "0193f6a4-...", "valor": 249.90 }
```

Regras:

- Enviar as duas formas do mesmo campo (`cliente` com `cliente_id`, ou `produto` com `produto_id`) devolve 400. A API nunca escolhe uma em silêncio, para um nome não ser gravado com o id de outro cadastro. Não enviar nenhuma também devolve 400.
- As formas são independentes por campo: `cliente` em texto com `produto_id` é válido.
- Em texto, o pedido sempre cadastra um cliente ou um produto novo, mesmo que a conta já tenha outro com o mesmo nome. Nome não identifica cadastro: quem quer usar um cadastro existente manda o id dele.
- O nome **não** é único. A conta pode ter dois clientes ou dois produtos com o mesmo nome, criados pelo pedido em texto ou pelo cadastro (`POST /customers`, `POST /products` ou as telas de cadastro).
- Cadastro criado pelo pedido nasce na mesma transação do pedido. O cliente nasce sem e-mail. O produto nasce com o preço igual ao `valor` do pedido.
- Id inexistente ou de outra conta devolve 404.

Decisão do dono em 17/12/2026: nome não é único, e quem não escolhe um cadastro existente está cadastrando um novo. A tela sugere os cadastros pelo nome; o texto digitado sem escolher a sugestão vai em texto e vira cadastro novo.

201 Created, com `Location: /orders/{id}` (pelo Nginx, `/api/orders/{id}`)

```json
{
  "id": "0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90",
  "cliente": "Maria Souza",
  "produto": "Curso de Excel",
  "cliente_id": "0193f6a3-...",
  "produto_id": "0193f6a4-...",
  "valor": 249.90,
  "status": "Pendente",
  "data_criacao": "2026-12-17T14:32:05.000Z"
}
```

Os atributos `id`, `cliente`, `produto`, `valor`, `status` e `data_criacao` são os do enunciado, com `cliente` e `produto` em texto (o nome no momento da venda). `cliente_id` e `produto_id` são campos adicionais.

GET /orders/{id} acrescenta:

```json
"historico": [
  { "status_anterior": null, "status_novo": "Pendente", "ocorrido_em": "2026-12-17T14:32:05.000Z" },
  { "status_anterior": "Pendente", "status_novo": "Processando", "ocorrido_em": "2026-12-17T14:32:06.000Z" },
  { "status_anterior": "Processando", "status_novo": "Finalizado", "ocorrido_em": "2026-12-17T14:32:11.000Z" }
]
```

Erro de validação (400):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Dados inválidos.",
  "status": 400,
  "errors": { "valor": ["Valor deve ser maior que zero."] },
  "trace_id": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

### GET /orders

Array com os pedidos da conta, cada um no formato da resposta do POST, paginado como toda lista ("Paginação das listas"). Sem parâmetros, os 100 mais recentes.

| query | o que faz |
|---|---|
| `status` | `Pendente`, `Processando` ou `Finalizado`, com a grafia exata |
| `busca` | trecho do nome do cliente ou do produto guardado no pedido, sem diferenciar maiúsculas |
| `ordem` | `campo:direcao`, com o campo `data_criacao`, `valor`, `cliente` ou `produto` e a direção `asc` ou `desc`. Padrão: `data_criacao:desc` |

- Os filtros valem juntos. Filtro em branco não filtra.
- Em empate na ordem, o id desempata na mesma direção. `cliente` e `produto` ordenam sem diferenciar maiúsculas.
- `X-Total-Count` conta o que os filtros encontraram.

### GET /orders/summary

A contagem de pedidos da conta por status, sempre com os três, zero quando não há:

```json
{ "pendente": 2, "processando": 1, "finalizado": 9 }
```

### Erros

| rota | status | `codigo` | `title` |
|---|---|---|---|
| POST | 400 | | "Dados inválidos.", com `errors` em `cliente`, `produto` ou `valor` |
| POST | 400, 409, 422 | `idempotencia.*` | ver "Idempotência na API" |
| POST | 404 | `cliente.nao_encontrado` | "Cliente não encontrado." (`cliente_id` que não existe ou de outra conta) |
| POST | 404 | `produto.nao_encontrado` | "Produto não encontrado." (`produto_id` que não existe ou de outra conta) |
| GET da lista | 400 | | "Dados inválidos.", com `errors` em `status`, `ordem`, `pagina` ou `tamanho` |
| GET com id | 404 | `pedido.nao_encontrado` | "Pedido não encontrado." (id que não existe ou de outra conta) |
| GET com id | 404 | | "Recurso não encontrado." (id que não é UUID) |
| todas | 401 | | "Sessão ausente ou expirada. Entrar novamente para continuar." |

Mensagens de validação do POST: "Cliente informado de duas formas. Enviar só cliente ou só cliente_id.", "Cliente não informado. Enviar cliente ou cliente_id." (e as mesmas para produto), "Valor deve ser maior que zero.", "Use no máximo duas casas decimais.", "Valor acima do limite de R$ 9.999.999.999,99.", "Campo obrigatório." e "Use no máximo 120 caracteres.". Da lista: "Status inválido. Use Pendente, Processando ou Finalizado." e "Ordem inválida. Use campo:direcao, com data_criacao, valor, cliente ou produto e asc ou desc.".

### Concorrência

| disputa | fila por | resultado |
|---|---|---|
| pedido e exclusão do mesmo cadastro | cadastro | ou o pedido responde 201 e a exclusão 409, ou a exclusão responde 204 e o pedido 404 |

O pedido em texto não pede trava: só cadastra. Por id, pede as travas sempre na mesma ordem, cliente antes de produto.

### Decidido por padrão

| decisão | alternativa |
|---|---|
| Os erros de forma (as duas ou nenhuma) saem no campo de texto, `cliente` ou `produto` | erro no campo de id, ou sem campo |
| A forma de cliente e produto é conferida junto com as regras de cada campo: um corpo vazio responde os erros de `valor`, `cliente` e `produto` de uma vez | conferir a forma só depois que os campos passam |
| Todo nome é guardado sem espaços nas pontas e com os espaços repetidos reduzidos a um | guardar como foi digitado |
| O produto cadastrado pelo pedido guarda o `valor` como preço; o pedido guarda o preço do produto existente na hora da venda, que pode ser diferente do `valor` | recusar `valor` diferente do preço cadastrado |
| `ordem` aceita só `data_criacao`, `valor`, `cliente` e `produto` | ordenar também por `status` e `id` |
| `status` com outra grafia (`pendente`) responde 400 | aceitar sem diferenciar maiúsculas |
| O resumo é um objeto com os três status em minúsculas | array de `{ status, quantidade }` |

---

## Middlewares e filtros, escritos uma vez só

Tratamento de erro (exceção vira ProblemDetails, sem stack trace fora do desenvolvimento), autenticação, `ContaAtual`, idempotência nos POSTs, rate limit, correlação com o trace_id em toda resposta de erro.

### Formato dos erros

Todo erro sai em `application/problem+json`, com `type`, `title`, `status` e `trace_id`. O `trace_id` é o trace id W3C da requisição (32 caracteres hexadecimais), o mesmo que se procura no painel de observabilidade. O `type` aponta para a seção do status na RFC 9110, inclusive no 422. São três origens, e a tela lê as três do mesmo jeito:

| origem | `title` | campos a mais |
|---|---|---|
| Erro de domínio (regra, conflito, não encontrado, sessão, módulo indisponível) | a mensagem do erro | `codigo`, estável, no formato `contexto.motivo` |
| Entrada inválida | "Dados inválidos." | `errors` por campo, nos nomes do JSON |
| Resposta do framework (sem sessão, rota inexistente, corpo ilegível, limite, exceção) | texto fixo por status | nenhum |

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "E-mail ou senha incorretos. Após 5 tentativas erradas, o acesso fica bloqueado por 15 minutos.",
  "status": 401,
  "codigo": "usuario.credenciais_invalidas",
  "trace_id": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

Textos fixos por status: 400 "Requisição inválida. Conferir o formato do corpo enviado.", 401 "Sessão ausente ou expirada. Entrar novamente para continuar.", 404 "Recurso não encontrado.", 429 "Muitas requisições. Aguardar antes de tentar novamente." (com `Retry-After` em segundos) e 500 "Erro inesperado. Tentar novamente em instantes.".

Decidido por padrão:

| decisão | alternativa |
|---|---|
| No erro de domínio, `title` leva a mensagem e `codigo` leva o código estável | título fixo por status, com a mensagem em `detail` |
| Rota que não existe responde 401 a quem não tem sessão e 404 a quem tem | 404 para todos |
| `/openapi/v1.json` é público: o frontend gera os tipos a partir dele sem sessão | exigir sessão também no contrato |
| A exceção não tratada responde sem detalhe em qualquer ambiente, e o stack trace fica só no log | mostrar o detalhe em desenvolvimento |

---

## Login seguro

### Rotas

| método | rota | o que faz |
|---|---|---|
| POST | /auth/register | cria a conta e o primeiro usuário, já entra |
| POST | /auth/login | devolve o access token no corpo e o refresh token em cookie |
| POST | /auth/refresh | troca o refresh token por um novo e devolve um access token novo |
| POST | /auth/logout | revoga a família do refresh token e apaga o cookie |
| GET | /auth/me | dados do usuário e da conta atuais |

### Regras

- Senha com o `PasswordHasher` do ASP.NET Core Identity (PBKDF2 com HMAC-SHA512), sem carregar o Identity inteiro. Senha nunca em texto puro, nunca em log.
- Senha de 8 a 128 caracteres.
- Access token JWT de 15 minutos, assinado com chave vinda do `.env` (mínimo de 32 bytes), com `sub` (usuário), `conta_id` e `jti`. Validação de emissor, audiência e validade, com tolerância de 30 segundos.
- No frontend, o access token fica só em memória. Nunca em localStorage.
- Refresh token aleatório de 32 bytes, válido por 7 dias, em cookie `HttpOnly`, `Secure`, `SameSite=Strict` e `Path=/api/auth`. No banco fica só o hash SHA-256.
- Rotação a cada uso. Se um refresh token já usado aparecer de novo, a família inteira é revogada e a sessão cai. Isso pega token roubado.
- Depois de 5 tentativas erradas, o usuário fica bloqueado por 15 minutos.
- Mensagem de erro genérica, que não diz se o e-mail existe: e-mail sem cadastro, senha errada e usuário bloqueado respondem igual. Quando o e-mail não existe, o servidor verifica a senha contra um hash falso mesmo assim, para o tempo de resposta não denunciar. Durante o bloqueio a senha também é conferida, pelo mesmo motivo.
- Rate limit com o RateLimiter do ASP.NET Core: login com 10 por minuto por IP (o bloqueio de 5 tentativas é por usuário e age antes), cadastro com 3 por minuto por IP, e um limite geral por usuário nas rotas autenticadas. Resposta 429 com `Retry-After`.
- O refresh, que usa cookie, também confere o header `Origin`, além do SameSite.
- Nginx com headers de segurança: Content-Security-Policy, X-Content-Type-Options, Referrer-Policy e frame-ancestors 'none'.
- Logs estruturados sem senha, sem token e com o e-mail mascarado.

### Requisições e respostas

Todas as respostas de `/auth` levam `Cache-Control: no-store`, inclusive as que a requisição não chega ao endpoint para gerar (corpo ilegível, validação, sessão ausente e limite estourado).

`POST /auth/register`

```json
{ "nome_da_conta": "Loja da Maria", "nome": "Maria Souza", "email": "maria@exemplo.com", "senha": "uma senha de 8 a 128 caracteres" }
```

201 Created, com o refresh token no cookie:

```json
{ "access_token": "eyJhbGciOiJIUzI1NiIs...", "expira_em": "2026-12-17T14:47:05.000Z" }
```

`POST /auth/login`

```json
{ "email": "maria@exemplo.com", "senha": "..." }
```

200 OK, com o mesmo corpo do cadastro e o refresh token no cookie. Cada login abre uma sessão própria (uma família de refresh tokens).

`POST /auth/refresh`

Sem corpo. Lê o cookie `refresh_token` e exige o header `Origin` com uma das origens permitidas (`Sessao:OrigensPermitidas`). 200 OK, com o mesmo corpo do login e um refresh token novo no cookie.

`POST /auth/logout`

Sem corpo, com o access token no header `Authorization` e o cookie. 204 No Content, com o cookie apagado.

`GET /auth/me`

```json
{
  "usuario": { "id": "0193f6a1-...", "nome": "Maria Souza", "email": "maria@exemplo.com" },
  "conta": { "id": "0193f6a0-...", "nome": "Loja da Maria" }
}
```

Cookie do refresh token: `refresh_token`, `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api/auth`, com a validade do token (7 dias). O valor nunca aparece no corpo.

Access token: `sub` (id do usuário), `conta_id`, `jti`, `iss`, `aud`, `iat`, `nbf` e `exp`, assinado com HS256.

### Erros

| rota | status | `codigo` | `title` |
|---|---|---|---|
| register, login | 400 | | "Dados inválidos.", com `errors` em `nome_da_conta`, `nome`, `email` e `senha` |
| register | 409 | `usuario.email_ja_cadastrado` | "E-mail já cadastrado. Entrar com este e-mail ou usar outro." |
| login | 401 | `usuario.credenciais_invalidas` | "E-mail ou senha incorretos. Após 5 tentativas erradas, o acesso fica bloqueado por 15 minutos." (e-mail sem cadastro, senha errada ou usuário bloqueado) |
| refresh | 401 | `refresh_token.inativo` | "Sessão expirada. Entrar novamente para continuar." (cookie ausente, desconhecido, já usado, revogado ou vencido) |
| refresh | 401 | `sessao.origem_nao_permitida` | "Origem da requisição não permitida." |
| logout, me | 401 | | "Sessão ausente ou expirada. Entrar novamente para continuar." (sem token, ou token vencido, adulterado, de outro emissor ou de outra audiência) |
| logout, me | 401 | `sessao.invalida` | "Sessão inválida. Entrar novamente para continuar." (token válido que não corresponde mais a um usuário da conta) |
| todas | 429 | | "Muitas requisições. Aguardar antes de tentar novamente.", com `Retry-After` |

Mensagens de validação: "Campo obrigatório.", "Use no máximo 120 caracteres.", "E-mail inválido. Use o formato nome@dominio.com." e "Senha deve ter de 8 a 128 caracteres.". São as mesmas regras e os mesmos textos do domínio.

### Limites de requisição

| limite | padrão | contado por | configuração |
|---|---|---|---|
| login | 10 por minuto | IP | `LimitesDeRequisicao:LoginPorMinuto` |
| cadastro | 3 por minuto | IP | `LimitesDeRequisicao:CadastroPorMinuto` |
| geral | 120 por minuto | usuário; sem sessão, IP | `LimitesDeRequisicao:GeralPorMinuto` |
| streams de tempo real | 5 abertos ao mesmo tempo | usuário | `LimitesDeRequisicao:ConexoesDeTempoRealPorUsuario` |
| perguntas | 10 por minuto | usuário | `LimitesDeRequisicao:PerguntasPorMinuto` |

O limite geral vale para todas as rotas, somado aos outros, menos `/health/*`. O dos streams conta conexões abertas, e não requisições: a vaga volta quando um stream termina, e o 429 dele sai sem `Retry-After`. No compose, a API lê o IP do navegador no `X-Forwarded-For` que o Nginx envia.

### Concorrência

Requisições simultâneas que disputam o mesmo dado rodam em fila, uma de cada vez, por uma trava consultiva do Postgres presa à transação:

| disputa | fila por | resultado |
|---|---|---|
| cadastros com o mesmo e-mail | e-mail | um responde 201 e os outros 409 |
| logins no mesmo e-mail | e-mail | toda senha errada conta para o bloqueio |
| renovações com o mesmo refresh token | sessão | uma responde 200 e as outras 401; como as outras chegam com um token já usado, a sessão cai |
| renovação e logout da mesma sessão | sessão | o logout revoga a sessão inteira, com o token que a renovação acabou de emitir |

O frontend faz uma renovação por vez: duas ao mesmo tempo, com o mesmo cookie, encerram a sessão.

### Decidido por padrão

| decisão | alternativa |
|---|---|
| O cadastro recebe `nome_da_conta` e `nome`, e responde 201 sem `Location` | nome da conta tirado do nome do usuário; responder 200 |
| O bloqueio responde como a senha errada, com o mesmo status, código e texto, e o texto avisa da regra do bloqueio | resposta própria para o bloqueio, que diria que o e-mail tem cadastro |
| Refresh de origem não permitida, ou sem o header `Origin`, responde 401 e não gasta o token | 403; aceitar requisição sem `Origin` |
| Refresh recusado manda o navegador apagar o cookie | deixar o cookie vencer sozinho |
| Reuso de refresh token derruba a família dele, e as outras sessões do usuário continuam | derrubar todas as sessões do usuário |
| Logout exige o access token. Sem cookie, ou com o cookie de outro usuário, responde 204 e não revoga nada | logout público, só pelo cookie |
| O limite geral é de 120 por minuto e, sem sessão, conta por IP: é o que limita o refresh | refresh sem limite |
| O e-mail vai para o log com a primeira letra e o domínio (`m***@exemplo.com`) | hash do e-mail |

### Contas de demonstração

Um seed opcional, ligado por variável de ambiente, cria duas contas de demonstração com clientes, produtos e alguns pedidos. As credenciais de demonstração ficam no `.env.example`, marcadas como só para demonstração. Assim dá para testar o isolamento entrando nas duas.

O seed roda no Migrator a cada subida e não mexe em conta que já existe. Com `SEED_DEMO` desligado, ou sem e-mail e senha, não cria nada. E-mail ou senha fora das regras do cadastro interrompem a subida.

Cada conta ganha 4 clientes, 4 produtos e 12 pedidos, com dados diferentes nas duas. Os pedidos passam pelo agregado e já nascem Finalizado, com o histórico completo, criados nos últimos seis dias. Conta que já tem pedido fica como está.

Decidido por padrão: os pedidos de demonstração não geram mensagem no outbox, para o publicador e o worker não os processarem de novo. A alternativa era gravar as mensagens já marcadas como enviadas.

---

## Clientes e produtos

### Rotas

| método | rota | o que faz |
|---|---|---|
| GET | /customers, /products | lista os cadastros da conta, com filtros por nome e paginação |
| POST | /customers, /products | cadastra. Exige `Idempotency-Key` |
| GET | /customers/{id}, /products/{id} | detalhe |
| PUT | /customers/{id}, /products/{id} | troca o cadastro inteiro |
| DELETE | /customers/{id}, /products/{id} | exclui o cadastro que não tem pedido |

### Regras

- O cadastro pertence à conta do token. Cadastro de outra conta responde 404, como um id que não existe.
- O nome não é único: a conta pode ter dois clientes ou dois produtos com o mesmo nome.
- Nome de 1 a 120 caracteres, guardado sem espaços nas pontas e com um espaço só entre as palavras.
- O e-mail do cliente é opcional. Campo ausente ou nulo é cliente sem e-mail. Informado, segue a regra de todo e-mail e é guardado em minúsculas.
- Preço maior que zero, com até duas casas decimais e até 9.999.999.999,99. Valor com mais de duas casas é recusado, sem arredondar. No JSON o preço sai sempre com duas casas (`10.50`).
- O PUT troca o cadastro inteiro: cliente alterado sem `email` fica sem e-mail. Alterar não muda os pedidos já feitos.
- Cadastro com pedido não é excluído (409) e continua podendo ser alterado.
- O `id` é gerado pela API (UUID v7). O `criado_em` não muda na alteração.

### Requisições e respostas

`POST /customers` e `PUT /customers/{id}`

```json
{ "nome": "Maria Souza", "email": "maria@exemplo.com" }
```

201 Created no POST, com `Location: /customers/{id}`, e 200 OK no PUT e no `GET /customers/{id}`:

```json
{ "id": "0193f6a3-7c1e-7b3a-9c51-2f4e8d1a6b90", "nome": "Maria Souza", "email": "maria@exemplo.com", "criado_em": "2026-12-17T14:32:05.000Z" }
```

Cliente sem e-mail sai com `"email": null`.

`POST /products` e `PUT /products/{id}`

```json
{ "nome": "Curso de Excel", "preco": 249.90 }
```

201 Created no POST, com `Location: /products/{id}`, e 200 OK no PUT e no `GET /products/{id}`:

```json
{ "id": "0193f6a4-7c1e-7b3a-9c51-2f4e8d1a6b90", "nome": "Curso de Excel", "preco": 249.90, "criado_em": "2026-12-17T14:32:05.000Z" }
```

`DELETE /customers/{id}` e `DELETE /products/{id}`: 204 No Content, sem corpo.

### Listas

`GET /customers` e `GET /products` devolvem um array com os mesmos objetos do detalhe, paginado como toda lista ("Paginação das listas").

| query | o que faz |
|---|---|
| `busca` | trecho do nome, sem diferenciar maiúsculas |
| `nome` | o nome inteiro, sem diferenciar maiúsculas e sem contar espaços nas pontas ou repetidos |
| `ordem` | `campo:direcao`, com a direção `asc` ou `desc`. Em `/customers`, o campo `nome`, `email` ou `criado_em`; em `/products`, `nome`, `preco` ou `criado_em`. Padrão: `nome:asc` |

- Os dois filtros valem juntos. Filtro em branco não filtra, e `ordem` em branco é a ordem padrão.
- `nome` ordena sem diferenciar maiúsculas; o e-mail já é guardado em minúsculas. Cliente sem e-mail fica no fim nas duas direções.
- Em empate na ordem, o id desempata na mesma direção. O id segue a ordem de cadastro.
- `X-Total-Count` conta o que os filtros encontraram.

### Erros

| rota | status | `codigo` | `title` |
|---|---|---|---|
| POST, PUT | 400 | | "Dados inválidos.", com `errors` em `nome`, `email` ou `preco` |
| GET da lista | 400 | | "Dados inválidos.", com `errors` em `ordem`, `pagina` ou `tamanho` |
| POST | 400, 409, 422 | `idempotencia.*` | ver "Idempotência na API" |
| GET, PUT e DELETE com id | 404 | `cliente.nao_encontrado` | "Cliente não encontrado." (id que não existe ou de outra conta) |
| GET, PUT e DELETE com id | 404 | `produto.nao_encontrado` | "Produto não encontrado." (id que não existe ou de outra conta) |
| GET, PUT e DELETE com id | 404 | | "Recurso não encontrado." (id que não é UUID) |
| DELETE | 409 | `cliente.com_pedidos` | "Cliente com pedidos não pode ser excluído." |
| DELETE | 409 | `produto.com_pedidos` | "Produto com pedidos não pode ser excluído." |
| todas | 401 | | "Sessão ausente ou expirada. Entrar novamente para continuar." |

Mensagens de validação: "Campo obrigatório.", "Use no máximo 120 caracteres.", "E-mail inválido. Use o formato nome@dominio.com.", "Valor deve ser maior que zero.", "Use no máximo duas casas decimais." e "Valor acima do limite de R$ 9.999.999.999,99.". São as mesmas regras e os mesmos textos do domínio. Da lista: "Ordem inválida. Use campo:direcao, com nome, email ou criado_em e asc ou desc." em `/customers` e "Ordem inválida. Use campo:direcao, com nome, preco ou criado_em e asc ou desc." em `/products`.

### Concorrência

Quem altera, exclui ou usa o mesmo cadastro roda em fila, um de cada vez, pela trava consultiva do Postgres presa à transação:

| disputa | fila por | resultado |
|---|---|---|
| exclusões simultâneas do mesmo cadastro | cadastro | uma responde 204 e as outras 404 |
| alteração e exclusão do mesmo cadastro | cadastro | a alteração que chega depois da exclusão responde 404 |
| exclusão e pedido novo para o mesmo cadastro | cadastro | ou o pedido chega antes e a exclusão responde 409, ou a exclusão chega antes e o pedido não encontra o cadastro |

A criação de pedidos pede a mesma trava ao usar um cadastro. As chaves estão em `docs/ARQUITETURA.md` ("Repositórios e casos de uso").

### Decidido por padrão

| decisão | alternativa |
|---|---|
| O cadastro responde 201 com `Location`, como `POST /orders` | 201 sem `Location`, como o cadastro de conta |
| `email` ausente ou nulo é cliente sem e-mail, e texto em branco é recusado com 400 | tratar o texto em branco como sem e-mail |
| `preco` ausente responde "Campo obrigatório." | "Valor deve ser maior que zero." |
| O PUT troca o cadastro inteiro | alteração parcial, campo a campo |
| A lista aceita `ordem` por nome, e-mail ou data de cadastro (clientes) e por nome, preço ou data de cadastro (produtos), com padrão `nome:asc` sem diferenciar maiúsculas. Decisão do dono em 17/12/2026 | lista só por nome |
| Cliente sem e-mail fica no fim nas duas direções de `email` | a ordem do Postgres, que o põe no começo em `email:desc` |
| A ordem por `email`, `preco` e `criado_em` não tem índice próprio: a conta filtra antes e a lista de cadastro é pequena, como a ordem de pedidos por `valor` | um índice `(conta_id, campo)` para cada campo |
| `busca` e `nome` diferenciam acento: "joao" não encontra "João" | busca que ignora acento |
| Cadastro não encontrado tem código próprio (`cliente.nao_encontrado`, `produto.nao_encontrado`) | um código só para todo recurso |

---

## Idempotência na API

- Todo POST que cria algo (`/orders`, `/customers` e `/products`) exige o header `Idempotency-Key` (UUID). Sem o header, ou com valor que não é UUID, a resposta é 400.
- A chave vale por conta e por 24 horas. A mesma chave em duas contas não se enxerga. Chave vencida é tratada como nova e sobrescrita.
- A tabela `chaves_idempotencia` guarda a conta, a chave, a rota, o hash do corpo, a situação (em andamento ou concluída), o status HTTP e a resposta.
- Uma transação só: a chave, o que o caso de uso grava e a resposta guardada são confirmados juntos, ou nada é. A chave entra como "em andamento" e passa a "concluída", com a resposta, na mesma transação.
- Mesma chave com o mesmo conteúdo devolve a resposta guardada, com o mesmo status e o header `Idempotent-Replayed: true`, sem rodar o caso de uso. É a resposta da primeira vez, mesmo que o recurso tenha mudado depois.
- "Mesmo conteúdo" é o hash SHA-256 do corpo já lido, escrito de volta no formato da API. Espaço em branco e ordem dos campos não contam.
- Mesma chave com conteúdo diferente, ou em outra rota, devolve 422.
- Mesma chave ainda em andamento (requisição paralela) devolve 409. A requisição em andamento é reconhecida por uma trava consultiva do Postgres tentada sem esperar (`pg_try_advisory_xact_lock`), presa à transação. Se o processo cair no meio, o banco desfaz a transação e solta a trava: a chave não fica presa.
- Só resposta de sucesso é guardada. Resposta de erro desfaz o que a requisição gravou e deixa a chave livre: a requisição corrigida segue com a mesma chave.
- Entrada inválida é recusada antes de a chave ser reservada.
- O frontend gera a chave quando a página do formulário abre e reaproveita a mesma chave em qualquer reenvio.
- Implementado como filtro de endpoint aplicado aos POSTs, escrito uma vez só.
- O worker apaga as chaves vencidas de todas as contas uma vez por hora, por uma função do banco que só alcança linhas com a validade no passado (`docs/ARQUITETURA.md`, "Worker"). Entre uma limpeza e outra, a chave vencida continua na tabela e é sobrescrita se voltar a ser usada.

### Erros

| situação | status | `codigo` | `title` |
|---|---|---|---|
| sem o header | 400 | `idempotencia.chave_obrigatoria` | "Header Idempotency-Key obrigatório. Enviar um UUID." |
| header que não é UUID | 400 | `idempotencia.chave_invalida` | "Idempotency-Key inválida. Enviar um UUID." |
| mesma chave ainda em andamento | 409 | `idempotencia.em_andamento` | "Requisição com esta Idempotency-Key ainda em andamento. Aguardar e tentar novamente." |
| mesma chave com outro conteúdo ou em outra rota | 422 | `idempotencia.chave_reutilizada` | "Idempotency-Key já usada em outra requisição. Gerar uma chave nova." |

### Decidido por padrão

| decisão | alternativa |
|---|---|
| A chave usada em outra rota responde 422, com o mesmo erro do conteúdo diferente | erro próprio para a rota |
| De várias requisições simultâneas com a mesma chave, uma cria e cada uma das outras responde 409 ou repete a resposta, conforme chegue durante ou depois da primeira | segurar as outras até a primeira terminar |
| A resposta repetida leva o status, o corpo e o `Location`, guardados juntos na coluna `resposta`. Outros headers não são guardados | coluna nova para os headers |
| A validação da entrada roda antes da idempotência: corpo inválido responde 400 de validação mesmo sem a chave | conferir a chave primeiro |

---

## Tempo real

### Rota

`GET /orders/stream`, com o access token no header `Authorization`, como toda rota autenticada. O `EventSource` nativo do navegador não envia headers, então o frontend lê o SSE via `fetch` com stream (por exemplo, a biblioteca @microsoft/fetch-event-source).

| resposta | quando |
|---|---|
| 200, `text/event-stream` | stream aberto. Headers: `Cache-Control: no-cache, no-store` e `X-Accel-Buffering: no` |
| 401 | sem token, ou token inválido ou vencido, em ProblemDetails, como toda rota |
| 429 | o usuário já tem 5 streams abertos ("Limites de requisição"), em ProblemDetails, sem `Retry-After` |

### Formato

Um evento `status` por mudança de status de um pedido da conta, com o JSON em uma linha `data`:

```
event: status
data: {"event_type":"OrderStatusChanged","correlation_id":"0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90","versao":1,"pedido_id":"0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90","conta_id":"0193f6a0-1d2e-7f40-8a11-5b6c7d8e9f01","status_anterior":"Pendente","status_novo":"Processando","ocorrido_em":"2026-12-17T14:32:06.000Z","cliente_nome":"Maria Souza","produto_nome":"Curso de Excel"}

```

Os campos são os da mensagem StatusDoPedidoAlterado ("Mensagens na fila"), na mesma ordem. `ocorrido_em` sai no formato da API, em UTC com milissegundos, igual ao do histórico em `GET /orders/{id}`.

Depois de 15 segundos sem evento, um comentário de keep-alive, que o leitor de SSE ignora:

```
: keep-alive

```

### Regras

- A conta sai só do token. O stream recebe os avisos dos pedidos dessa conta e de nenhuma outra.
- A conta de destino sai da mensagem, que a leva no header `conta_id` e no corpo. Aviso sem conta, com contas diferentes nos dois, ou ilegível é descartado com log e não chega a ninguém.
- Cada instância da API tem a própria fila no RabbitMQ e recebe todos os avisos, e entrega cada um só aos streams que ela segura. Com várias instâncias, cada tela recebe o aviso pela instância em que está conectada.
- Os avisos de um pedido chegam na ordem em que foram publicados: Processando antes de Finalizado.
- O servidor encerra o stream quando o access token vence (claim `exp`), quando a API para e quando a fila da conexão enche. Token já vencido, aceito pela tolerância de 30 segundos, abre o stream e o encerra na hora.
- Cada stream tem uma fila de até 100 avisos à espera de serem escritos. Cliente que não lê e deixa a fila encher tem o stream encerrado depois de receber o que já estava nela; os outros streams da conta continuam.
- Stream encerrado, por qualquer lado e por qualquer motivo, sai da memória da API.
- Aviso é aviso, não dado: sem stream aberto ele não é guardado, e o estado atual está sempre nas consultas.

### O que o frontend faz

- Abre o stream depois do login, com o access token em memória. Um stream só por aba, aberto pela moldura do app enquanto há sessão e fechado ao sair.
- Ao receber `status`, atualiza a linha do pedido e o resumo e mostra o toast. Ignora comentários e tipos de evento que não conhece.
- Quando o stream termina ou cai (token vencido, rede, 429, API parando), renova o token se ele venceu e reconecta com espera crescente.
- Fallback: enquanto não reconecta, consulta `GET /orders/summary` e a página atual da lista a cada 3 segundos e mostra o aviso "Atualização em tempo real pausada. Consultando a cada 3 segundos.". Ao reconectar, faz uma consulta completa para não perder eventos do intervalo.

Decidido por padrão no frontend:

| decisão | alternativa |
|---|---|
| Stream que termina (token vencido, servidor encerrando) renova a sessão pela renovação única e reconecta sem aviso; 401 ao abrir renova uma vez | decodificar o `exp` do token para renovar antes |
| Queda, 429, erro do servidor e renovação sem resposta mostram o aviso e tentam de novo em 1, 2, 4, 8 e depois a cada 15 segundos | espera fixa; parar depois de N tentativas |
| Stream que o servidor fecha em menos de 5 segundos conta como queda, para não virar laço de renovações | reconectar sempre na hora |
| Com o aviso no ar, o detalhe aberto também é consultado a cada 3 segundos, junto do resumo e da página atual | só o resumo e a lista |
| O aviso aplica o status na linha e no detalhe que já estão na tela, só para a frente na sequência, e consulta de novo o resumo e as listas filtradas por status ou que não têm o pedido | consultar tudo a cada aviso |

### Decidido por padrão

| decisão | alternativa |
|---|---|
| O evento leva o corpo da mensagem lido e escrito de novo no formato da API, com a data em milissegundos | repassar os bytes da mensagem, com a data na precisão do relógio do worker |
| Keep-alive depois de 15 segundos sem evento | comentário a cada 15 segundos fixos, haja evento ou não |
| Até 5 streams abertos por usuário, contados pelo limitador de requisições, com 429 sem `Retry-After` | limite por conta; fila de espera pela vaga |
| Fila de 100 avisos por stream; cheia, o servidor encerra aquele stream | descartar o aviso mais antigo e manter o stream |
| Aviso ilegível ou sem a conta certa é confirmado e descartado, sem retry nem DLQ | DLQ também para os avisos |
| Eventos sem `id` e sem retomada por `Last-Event-ID`: a tela refaz a consulta completa ao reconectar | guardar os últimos avisos para retomar do ponto |

---

## Perguntas sobre os pedidos

### Regras do laço de ferramentas

- Ferramentas descritas com JSON Schema, com `strict` e `additionalProperties: false`.
- O id da conta é injetado pelo servidor a partir do contexto. Nunca é argumento do modelo: nenhuma ferramenta tem campo de conta, e campo que o schema não tem é recusado.
- Limites cortados no servidor, qualquer que seja o valor pedido pelo modelo (por exemplo, no máximo 20 itens).
- No máximo 8 rodadas de ferramenta por pergunta. Se o modelo pede ferramenta uma nona vez, a pergunta termina sem resposta.
- Timeout na chamada ao provedor e teto de 20 segundos para a pergunta inteira, contados pelo relógio do servidor. Cada chamada recebe o que sobra do teto.
- Todas as ferramentas são só de leitura.
- Os resultados de todas as ferramentas pedidas numa volta voltam ao modelo numa mensagem só, inclusive os recusados, marcados como erro.
- Chamada igual a uma já feita na mesma pergunta (mesma ferramenta, mesmos argumentos comparados como JSON) não roda de novo: volta o erro anterior, avisando que é repetição, ou o resultado anterior com o campo `nota` "Mesma consulta já feita nesta pergunta; resultado anterior repetido.". A consulta repetida não entra de novo em `consultas`, e a rodada conta para o limite.
- No schema de cada ferramenta, os campos obrigatórios vêm antes dos opcionais: com `strict`, o opcional declarado antes do obrigatório não chega à ferramenta (`docs/CLAUDE-API.md`).
- O modelo recebe a data de hoje na loja num bloco de sistema separado do prompt fixo ("Hoje é 17/12/2026 (quinta-feira), fuso America/Sao_Paulo."), para montar o período personalizado com o ano certo.

### Rotas

`POST /analytics/ask` com `{ "pergunta": "..." }`, até 300 caracteres. Exige sessão.

Resposta:

```json
{
  "resposta": "Hoje foram criados 12 pedidos, somando R$ 2.874,30.",
  "consultas": [
    { "ferramenta": "contar_pedidos", "argumentos": { "periodo": "hoje" }, "resultado": { "quantidade": 12 } },
    { "ferramenta": "somar_valor_pedidos", "argumentos": { "periodo": "hoje" }, "resultado": { "total": 2874.30, "total_formatado": "R$ 2.874,30" } }
  ]
}
```

`consultas` traz as ferramentas que rodaram, na ordem, com os argumentos como o modelo os escreveu e o resultado como o servidor devolveu a ele. Pedido de ferramenta recusado não entra. O assistente do frontend mostra as consultas usadas no balão da resposta, numa linha recolhível "Consultas: …", para a resposta poder ser conferida.

`GET /analytics/ask/status` diz se o módulo está ligado, sem chamar o provedor. Exige sessão. Responde 200 com `{ "ativo": true }` quando `ANTHROPIC_API_KEY` está configurada e `{ "ativo": false }` quando não está; sem sessão, 401. O assistente consulta quando o painel abre.

### Erros

| status | `codigo` | `title` |
|---|---|---|
| 400 | | "Dados inválidos.", com `errors` em `pergunta`: "Campo obrigatório." ou "Use no máximo 300 caracteres." |
| 401 | | "Sessão ausente ou expirada. Entrar novamente para continuar." |
| 429 | | "Muitas requisições. Aguardar antes de tentar novamente.", com `Retry-After` |
| 503 | `perguntas.desativado` | "Módulo de perguntas desativado. Configurar a chave do provedor no .env." |
| 503 | `perguntas.provedor_indisponivel` | "Provedor de IA indisponível. Tentar novamente em instantes." (erro HTTP, de rede ou limite do provedor, e fim de volta inesperado) |
| 503 | `perguntas.tempo_esgotado` | "Pergunta sem resposta em 20 segundos. Tentar novamente em instantes." |
| 503 | `perguntas.limite_de_consultas` | "Pergunta sem resposta depois de 8 consultas. Refazer a pergunta de forma mais direta." |
| 503 | `perguntas.resposta_incompleta` | "Resposta cortada no limite de tamanho. Refazer a pergunta de forma mais direta." |

### Ferramentas

| ferramenta | argumentos | retorno |
|---|---|---|
| contar_pedidos | `status` (opcional), `periodo` | `quantidade` |
| somar_valor_pedidos | `status` (opcional), `periodo` | `total` (duas casas) e `total_formatado` |
| tempo_medio_aprovacao | `periodo` | `media_segundos`, `media_formatada` ("4 min 12 s") e `quantidade` de pedidos considerados; sem pedido finalizado, média nula |
| listar_pedidos | `status` (opcional), `periodo`, `ordem` (opcional), `limite` (opcional, 1 a 20, padrão 10) | `pedidos`, cada um com `id`, `cliente`, `produto`, `valor`, `valor_formatado`, `status` e `criado_em` ("17/12/26 11:32") |
| ranking_produtos | `periodo`, `criterio` (`quantidade` ou `valor`), `limite` (opcional, 1 a 10, padrão 5) | `produtos`, cada um com `nome`, `quantidade`, `valor` e `valor_formatado` |
| ranking_clientes | `periodo`, `criterio`, `limite` (opcional, 1 a 10, padrão 5) | `clientes`, no mesmo formato |

- `periodo` é um enum: `hoje`, `ontem`, `ultimos_7_dias`, `este_mes`, `mes_passado`, `tudo` ou `personalizado` com `de` e `ate` em data (`AAAA-MM-DD`). O servidor calcula o intervalo no fuso America/Sao_Paulo, pela data de criação do pedido. O modelo não faz conta de data. Pergunta sem período usa `tudo`. Com outro período que não o personalizado, `de` e `ate` enviados junto são ignorados.
- `status` usa a grafia exata: `Pendente`, `Processando`, `Finalizado`, e a descrição do campo liga a pergunta ao valor ("pendentes" é `Pendente`). `ordem`: `mais_recentes` (padrão), `mais_antigos`, `maior_valor`, `menor_valor`.
- "Tempo de aprovação" é o tempo entre o Pendente e o Finalizado, calculado pelo histórico. Essa interpretação vai para o README.
- O servidor confere os argumentos contra o schema: campo que não existe, valor fora do enum, data fora do formato e personalizado sem `de` e `ate` voltam ao modelo como resultado com erro (`is_error`), nunca como exceção. A mensagem diz o campo, os valores aceitos e um exemplo, para o modelo corrigir a chamada: "Valor inválido em periodo. Use hoje, ontem, ultimos_7_dias, este_mes, mes_passado, tudo, personalizado. Exemplo: {"periodo":"hoje"}."
- Os resultados já vêm com os valores formatados em pt-BR, para o modelo só repetir.
- Todas as ferramentas são consultas do CQRS leve, passam pelo isolamento da "Isolamento entre contas" e são só de leitura. O modelo nunca escreve SQL.

### Proteções

- O prompt de sistema é fixo no servidor (`PromptDoSistema`). Ele restringe o assunto aos pedidos da conta, proíbe inventar, estimar ou completar valor (sem ferramenta que responda exatamente a pergunta, a resposta diz que não conseguiu obter o dado, sem número) e pede respostas diretas em pt-BR, com o número pedido logo no início e uma linha por item em listas e rankings. As regras estão em `docs/CLAUDE-API.md`. As respostas do assistente podem usar primeira pessoa e tratar a pessoa por "você"; decisão do dono, 17/12/2026.
- A pergunta é tratada como dado não confiável. Mesmo que alguém tente desviar o modelo, as ferramentas só leem a própria conta e só leem.
- Pergunta fora do assunto recebe uma resposta fixa, que cita exemplos válidos: "Pergunta fora do escopo dos pedidos. Exemplos: pedidos de hoje, valor finalizado no mês." A recusa do provedor (`stop_reason` `refusal`) e a resposta vazia recebem a mesma.
- Rate limit de 10 perguntas por minuto por usuário (`LimitesDeRequisicao:PerguntasPorMinuto`), somado ao limite geral.
- Limite de tokens de saída (4096 por chamada, raciocínio incluído) e timeout total de 20 segundos.
- Os logs guardam ferramentas usadas, voltas, tempo e tokens. O texto da pergunta e o da resposta não vão para o log.

### Provedor

- Fica atrás de uma interface (`IModeloDeLinguagem`), na aplicação; a implementação (`ModeloClaude`, `ConversaComClaude`) fica na infraestrutura, e só ela conhece o SDK. O teste de arquitetura recusa o SDK no domínio, na aplicação, na API e no worker.
- Provedor: Claude API, pelo SDK oficial `Anthropic` para C# (13.22.0), com o laço de tool use escrito à mão para manter o controle de limites, tempo e log. Modelo padrão `claude-haiku-5-5` (decisão do dono em 17/12/2026, depois da validação com a chave real em `docs/CLAUDE-API.md`), configurável por `IA_MODELO` (`IA__Modelo` no compose) entre `claude-haiku-5-5`, `claude-sonnet-5-5` e `claude-opus-5-5`; outro valor impede a API de subir. Decisão do dono em 15/12/2026, justificada no README.
- Cada chamada vai pelo endpoint beta de mensagens, com `output_config.effort` `low`, ferramentas estritas e `tool_choice` automático (o padrão). O raciocínio e o modelo de reserva do servidor dependem do modelo, conforme `docs/CLAUDE-API.md`: o Opus 5.5 e o Haiku 5.5 vão com raciocínio adaptativo e o Sonnet 5.5 com `between_tools`; só o Opus 5.5 e o Sonnet 5.5 levam a reserva (`fallbacks: "default"`, beta `server-side-fallback-2026-07-01`). O conteúdo de cada resposta do modelo, com os blocos de raciocínio, volta inteiro na chamada seguinte.
- Sem chave de API configurada (`ANTHROPIC_API_KEY` vazia), o módulo fica desligado. `GET /analytics/ask/status` responde `{ "ativo": false }`, e o painel do assistente já abre com o aviso de módulo desativado e o campo travado, com a mesma explicação do 503 que `POST /analytics/ask` responde: "Módulo de perguntas desativado. Configurar a chave do provedor no .env." O resto do sistema funciona normalmente sem a chave.
- Os testes usam um modelo falso com roteiro fixo (pergunta → ferramentas → resposta), o que permite golden test do fluxo sem chamar o provedor.

### Decidido por padrão

| decisão | alternativa |
|---|---|
| Tudo o que deixa a pergunta sem resposta responde 503 (`TipoDeErro.Indisponivel`, tipo novo), cada caso com o próprio `codigo`: desligado, provedor fora, tempo esgotado, limite de rodadas e resposta cortada | 422 para o limite de rodadas e para a resposta cortada; 504 para o tempo esgotado |
| O limite do provedor (429 da Claude API) também responde 503, e não 429: o 429 da rota é o limite de perguntas do usuário | repassar o 429 do provedor |
| "8 iterações" são 8 rodadas de ferramenta: o modelo é chamado até 9 vezes, e a nona volta só pode responder | 8 chamadas ao modelo no total |
| O assistente consulta `GET /analytics/ask/status` quando o painel abre e mostra o aviso de desativado sem esperar a primeira pergunta; o 503 da pergunta continua valendo | descobrir só com o primeiro 503 |
| `consultas` traz só as ferramentas que rodaram; o pedido recusado vai ao modelo, mas não à resposta | listar também os recusados, com o erro |
| Os períodos contam pela data de criação do pedido, também na média de aprovação | média pelos pedidos finalizados no período |
| `ultimos_7_dias` são hoje e os 6 dias anteriores; `este_mes` vai do dia 1 até hoje; `de` depois de hoje é cortado em hoje | 7 dias sem contar hoje; o mês inteiro |
| Os rankings agrupam pelo cadastro (o id guardado no pedido), com o nome do pedido; homônimos aparecem separados | agrupar pelo nome |
| Sem retry no código: as novas tentativas são as do SDK, dentro do prazo da pergunta | laço de retry próprio |
| Fora do personalizado, `de` e `ate` são ignorados, nem conferidos | recusar as datas (o que fez o modelo repetir a chamada em 17/12/2026) |
| Chamada igual a uma já feita não roda e devolve o erro ou o resultado anterior marcado como repetição, contando para o limite de rodadas | executar de novo; encerrar a pergunta na primeira repetição |
| A data de hoje vai num segundo bloco de sistema, depois do prompt fixo | aceitar dia e mês sem ano no período personalizado; a data dentro do prompt fixo |
| `IA_MODELO` fora dos três modelos aceitos impede a API de subir | desligar só o módulo de perguntas; mandar a chamada sem perfil |

---

## Mensagens na fila

A topologia, o publicador e o consumidor estão em `docs/ARQUITETURA.md` ("Mensageria"). Aqui fica o contrato das mensagens.

### Mensagem OrderCreated

Publicada na exchange `pedidos` com a routing key `pedido.criado`.

Propriedades AMQP:

| propriedade | valor |
|---|---|
| message_id | id da linha do outbox (UUID) |
| correlation_id | PedidoId |
| type | OrderCreated |
| content_type | application/json |
| delivery_mode | persistente (2) |
| headers | `conta_id` (texto), `versao` = 1, `tentativas` = 0 e, quando houver, `traceparent` (W3C, o do span de publicação, para o consumo continuar o mesmo trace). O cliente do RabbitMQ acrescenta `x-dotnet-pub-seq-no`, de uso dele na confirmação da publicação (`docs/RABBITMQ.md`) |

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

O corpo é o JSON guardado na coluna `payload` (jsonb) do outbox, publicado como está: a ordem dos campos é a do Postgres, e o consumidor não depende dela.

### Mensagem StatusDoPedidoAlterado

Mesmas propriedades, `type = OrderStatusChanged`, routing key `pedido.status_alterado`, e corpo com `pedido_id`, `conta_id`, `status_anterior`, `status_novo`, `ocorrido_em`, `cliente_nome` e `produto_nome` (para o toast). Uma mensagem por transição: Pendente para Processando e Processando para Finalizado.

Decidido por padrão: o corpo leva também `event_type`, `correlation_id` e `versao`, como o da OrderCreated, e as datas das duas mensagens saem em UTC terminadas em `Z`. A alternativa era deixar esses três campos só nas propriedades AMQP.

```json
{
  "event_type": "OrderStatusChanged",
  "correlation_id": "0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90",
  "versao": 1,
  "pedido_id": "0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90",
  "conta_id": "0193f6a0-1d2e-7f40-8a11-5b6c7d8e9f01",
  "status_anterior": "Pendente",
  "status_novo": "Processando",
  "ocorrido_em": "2026-12-17T14:32:06Z",
  "cliente_nome": "Maria Souza",
  "produto_nome": "Curso de Excel"
}
```

### Retry e DLQ

A mensagem que vai para uma fila de retry ou para a DLQ é a mesma: mesmas propriedades, mesmo corpo e mesmos headers, com dois headers trocados:

| header | valor |
|---|---|
| `tentativas` | quantas vezes a mensagem já voltou pelo retry: 1, 2 ou 3. Na DLQ, o valor da última tentativa |
| `motivo` | o código do erro de domínio (por exemplo `pedido.nao_encontrado`), `mensagem.invalida` ou o tipo da exceção. Nunca dado da mensagem |

Decidido por padrão:

| decisão | alternativa |
|---|---|
| Header `motivo` na mensagem que vai para o retry ou para a DLQ | só o log do worker |
| `tentativas` nasce em 0 na publicação | header ausente até a primeira falha |
