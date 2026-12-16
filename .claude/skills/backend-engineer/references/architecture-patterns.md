# Padrões de arquitetura do backend

O detalhe de cada decisão está em `docs/ARQUITETURA.md`. Aqui fica o "onde entra o quê" e as receitas.

## Camadas

| projeto | o que tem | pode referenciar | nunca |
|---|---|---|---|
| `Pedidos.Domain` | agregados, objetos de valor, ids tipados, eventos de domínio, erros de domínio, `Resultado` | nada | pacote externo, `DateTime.UtcNow`, I/O |
| `Pedidos.Application` | casos de uso (um handler por caso), portas (repositórios, fila, IA, `ContaAtual`), DTOs de consulta | `Domain` | EF Core, RabbitMQ, Npgsql, ASP.NET, `Infrastructure` |
| `Pedidos.Infrastructure` | `DbContext`, mapeamentos, migrations, interceptors (eventos, conta, RLS), repositórios, mensageria, hash e tokens, cliente da Claude API, telemetria | `Application`, `Domain` | regra de negócio |
| `Pedidos.Api` | endpoints por contexto, Request e Response, middlewares, filtro de idempotência, SSE, publicador do outbox (BackgroundService) | `Application`, `Infrastructure` (só para registrar) | `DbContext` direto, regra de negócio |
| `Pedidos.Worker` | consumidor que chama o caso de uso `ProcessarPedido` | `Application`, `Infrastructure` (só para registrar) | `DbContext` direto, regra de negócio |
| `Pedidos.Migrator` | aplica migrations, roda o seed de demonstração, termina | `Infrastructure` | |

Dentro de cada projeto, uma pasta por contexto: `Pedidos` (núcleo), `Catalogo`, `Clientes`,
`Identidade`, `Analises` (só leitura, só em `Application`), mais `Comum`.

## Esqueleto de um contexto (exemplo: Pedidos)

```
src/Pedidos.Domain/Pedidos/
  Pedido.cs                      raiz do agregado; Criar, IniciarProcessamento, Finalizar
  StatusDoPedido.cs              Pendente, Processando, Finalizado
  AlteracaoDeStatus.cs           linha do histórico, parte do agregado
  PedidoId.cs                    id tipado sobre UUID v7
  Eventos/PedidoCriado.cs  Eventos/StatusDoPedidoAlterado.cs
  ErrosDePedido.cs               erros de domínio com código estável
src/Pedidos.Application/Pedidos/
  IPedidoRepository.cs           porta
  CriarPedido/CriarPedidoHandler.cs  CriarPedidoComando.cs
  ProcessarPedido/ProcessarPedidoHandler.cs
  ListarPedidos/ListarPedidosHandler.cs  PedidoResumo.cs      consulta: AsNoTracking, direto em DTO
  ObterPedido/ObterPedidoHandler.cs  PedidoDetalhe.cs
src/Pedidos.Infrastructure/Persistencia/
  PedidosDbContext.cs
  Configuracoes/PedidoConfiguration.cs
  Repositorios/PedidoRepository.cs
  Migrations/
src/Pedidos.Api/Endpoints/
  PedidosEndpoints.cs            MapGroup("/orders"); um método por rota
  Pedidos/CriarPedidoRequest.cs  PedidoResponse.cs
```

## Receita: adicionar um endpoint

1. **Contrato.** Confirme a rota em `docs/API.md`. Se muda, altere o documento.
2. **Domínio.** A regra entra no agregado ou no objeto de valor. Transição inválida é erro de
   domínio. Transição repetida devolve "já estava neste status", sem evento nem histórico.
3. **Aplicação.** Um handler. Comando passa pelo agregado e pelo repositório. Consulta projeta em DTO
   com `AsNoTracking`. Regra que envolve mais de um agregado (cliente e produto da mesma conta,
   produto ativo, busca ou cadastro por nome quando o pedido chega em texto) fica no handler.
4. **Infraestrutura.** Mapeamento, repositório, migration quando a tabela muda.
5. **Borda.** `Request` e `Response` em records, com os nomes do JSON em `snake_case`. O endpoint só
   valida a entrada, chama o handler e converte o resultado. Em POST que cria, aplique o filtro de
   idempotência.
6. **Registro.** Handler e repositório no contêiner de dependências; rota no grupo do contexto.
7. **Testes.** Unidade, aplicação, integração e golden (`testing-strategy.md`).
8. **Tipos do front.** Avise que o OpenAPI mudou, para regenerar `frontend/src/shared/api/schema.d.ts`.

## Erro de domínio para HTTP

| situação | status | corpo |
|---|---|---|
| Entrada inválida | 400 | ProblemDetails com `errors` por campo, nos nomes do JSON |
| `Idempotency-Key` ausente em POST que cria | 400 | ProblemDetails |
| Sem token ou token inválido | 401 | ProblemDetails |
| Recurso inexistente **ou de outra conta** | 404 | ProblemDetails |
| Mesma chave de idempotência ainda em andamento | 409 | ProblemDetails |
| Mesma chave com corpo diferente; regra de negócio violada | 422 | ProblemDetails |
| Pedido em texto com mais de um cadastro de mesmo nome | 422 | ProblemDetails com `campo` e `candidatos` |
| Rate limit | 429 com `Retry-After` | ProblemDetails |
| Módulo de perguntas desligado ou provedor fora | 503 | ProblemDetails |

Todo erro leva `trace_id`. O tratador central está em `src/Pedidos.Api/Middlewares`. Endpoint nunca
monta erro à mão nem devolve stack trace.

## Mensagem

- Evento de domínio é interno. Evento de integração é contrato público, com `versao`.
- O interceptor de `SaveChanges` recolhe os eventos do agregado, converte e grava em
  `outbox_mensagens`, na mesma transação.
- O publicador (BackgroundService na API, usuário `pedidos_outbox`) lê com
  `FOR UPDATE SKIP LOCKED`, publica com confirm e só então marca `enviada_em`.
- O worker abre o contexto da conta com o `conta_id` da mensagem antes de tocar no pedido.
- O `traceparent` viaja no outbox e nos headers da mensagem.

## Migration

```bash
dotnet ef migrations add <Nome> --project src/Pedidos.Infrastructure --startup-project src/Pedidos.Migrator
```

Revise o arquivo gerado. Toda tabela tem schema explícito (`ToTable("pedidos", "pedidos")`); nada
nasce em `public`, e o histórico de migrations fica em `plataforma`. A migration que cria o schema
dá o `USAGE`. RLS (`ENABLE` e `FORCE ROW LEVEL SECURITY`, política `USING` e `WITH CHECK`) e GRANTs
entram em SQL na própria migration. Forward-only: migration em commit não se
edita.
