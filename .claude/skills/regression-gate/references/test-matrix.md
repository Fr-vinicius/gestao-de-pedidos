# Matriz de testes

## Níveis e comandos

| nível | onde | comando | precisa de Docker |
|---|---|---|---|
| Unidade do domínio | `backend/tests/Pedidos.Domain.Tests` | `npm run back:test` | não |
| Aplicação (casos de uso com repositórios falsos e `TimeProvider` falso) | `backend/tests/Pedidos.Application.Tests` | `npm run back:test` | não |
| Arquitetura | `backend/tests/Pedidos.ArchitectureTests` | `npm run arch:check` | não |
| Integração (Postgres e RabbitMQ reais, descartáveis) | `backend/tests/Pedidos.IntegrationTests` | `npm run back:test:integration` | sim |
| Golden (JSON aprovado em arquivo) | `backend/tests/Pedidos.GoldenTests` | `npm run back:test:integration` | sim |
| Front: model, shared, api, componentes | `frontend/src/**/*.test.ts(x)` | `npm run front:test` | não |
| Fronteiras do front | `eslint-plugin-boundaries` | `npm run front:lint` | não |
| Ponta a ponta | `frontend/e2e` | `npm run e2e` (com `npm run compose:up` antes) | sim |

Um teste só, de dentro de `backend/`: `dotnet test tests/Pedidos.IntegrationTests --filter "FullyQualifiedName~<Nome>"` e
`npm --prefix frontend run test -- <arquivo>`.

## O que cada mudança exige

### Backend

| mudou | teste obrigatório |
|---|---|
| Agregado, transição de status | unidade: cada transição válida, cada inválida, a repetida, e os eventos gerados |
| Objeto de valor | unidade: valores válidos, inválidos e igualdade |
| Erro de domínio novo | entra em `TiposDeErroTests`, com o tipo que decide a resposta |
| `DELETE` de cliente ou de produto | integração: exclui (204), inexistente ou de outra conta (404), com pedido (409 e o cadastro continua lá) |
| Caso de uso | aplicação: sucesso, cada erro de negócio, e o que não pode acontecer (nada gravado quando falha) |
| Endpoint | integração: sucesso, 400 de validação com `errors` por campo, 401 sem token, 404 de recurso de outra conta, cada erro documentado em `docs/API.md`; golden da resposta de sucesso |
| POST que cria | integração: mesma `Idempotency-Key` com mesmo corpo, com corpo diferente (422), sem a chave (400) |
| `POST /orders` | integração: cliente e produto em texto sempre cadastram um novo na mesma transação, mesmo com nome igual ao de um cadastro existente; dois pedidos em texto com o mesmo nome geram dois cadastros; por id usa o escolhido entre homônimos; texto com o nome de um cadastro de outra conta cadastra na própria conta; as duas formas do mesmo campo (400), nenhuma forma (400), id de outra conta (404); a métrica `pedidos.criados` só soma depois do commit |
| Tabela de negócio | integração: SQL direto com `pedidos_app` não vê outra conta; duas contas na mesma conexão do pool |
| Migration | sobe do zero num contêiner limpo (o `ApiFactory` de integração já faz isso); nenhuma tabela, enum, view ou sequência no schema `public` |
| Outbox, publicador | integração: pedido, histórico e outbox na mesma transação; mensagem com `correlation_id` e `type` certos |
| Worker, consumidor | integração: chega a Finalizado passando por Processando; mensagem repetida não duplica; worker interrompido retoma; falha repetida vai para a DLQ |
| Health check | integração: `ready` fica 503 quando a dependência cai |
| Login | integração: bloqueio após 5 tentativas; refresh token reutilizado derruba a família |
| Ferramenta de IA | aplicação: argumento inválido recusado, limite cortado no servidor, só dados da conta; golden do fluxo com o modelo falso |
| Regra de dependência entre camadas | arquitetura: teste novo em `Pedidos.ArchitectureTests` |
| Bug | teste que reproduz e falha antes da correção |

A lista completa dos 14 testes de integração obrigatórios está em `docs/ARQUITETURA.md` ("Testes").

### Frontend

| mudou | teste obrigatório |
|---|---|
| `model` (regra de status, schema de validação) | Vitest sem DOM, com as mensagens de erro exatas |
| `shared/lib` (formatadores) | Vitest sem DOM, em pt-BR |
| `api` (chamada, mapper) | Vitest com MSW: mapper nos dois sentidos, `Idempotency-Key` enviada, ProblemDetails virando erro de campo |
| Cliente HTTP (`shared/api/http.ts`) | MSW: renovação do token com chamadas paralelas, uma renovação só |
| Componente de `shared/ui` | Testing Library: estados, teclado, atributos de acessibilidade |
| Formulário | Testing Library: validação, botão desativado, mesma chave no reenvio |
| Toast | máximo de 3, pausa com o mouse, `role` certo |
| Tela ou fluxo novo | validação no navegador real (CLAUDE.md §13); fluxo principal no Playwright |

## Golden tests (Verify)

O arquivo `.verified.*` é a resposta aprovada e fica versionado. Quando o teste falha, o Verify grava
um `.received.*` ao lado. Leia a diferença. Se a mudança era pedida, o `.received` vira o novo
`.verified` (renomear o arquivo) e a diferença entra no relatório como comportamento alterado, com o
`docs/API.md` junto. Se não era, o código está errado. `.received.*` nunca é versionado.

Golden novo: rode duas vezes seguidas e confira que o `.received` da segunda é igual ao da primeira
antes de aprovar. O que varia já sai do arquivo (relógios falsos parados, ids numerados, traceparent e
tokens trocados por marcadores; `docs/ARQUITETURA.md`, "Golden tests"). Valor que muda entre as duas
rodadas é um scrubber faltando ou um relógio de verdade no caminho, nunca motivo para aprovar.

## Provar que uma falha já existia

```bash
git worktree add ../_base <hash-do-ultimo-commit>
cd ../_base && npm --prefix frontend ci && npm run verify
cd - && git worktree remove ../_base
```

Só depois de ver a mesma falha na base é que ela pode ser relatada como anterior. Mesmo assim ela
entra no relatório.

## O que um teste nunca faz

Não chama a Claude API. Não aponta para o banco nem para o broker do compose. Não depende da ordem
de execução nem do relógio de verdade (use `TimeProvider`). Não usa `Thread.Sleep` para esperar
mensagem: espera por condição com tempo limite. Não deixa contêiner de pé no fim.
