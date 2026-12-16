# Revisão final do backend

Passe por esta lista antes de chamar a `regression-gate`. Cada item é do `CLAUDE.md` deste projeto.

## Enunciado

- [ ] `POST /orders`, `GET /orders` e `GET /orders/{id}` continuam respondendo como `docs/DESAFIO.md` descreve.
- [ ] O pedido sai com `id`, `cliente`, `produto`, `valor`, `status` e `data_criacao`, com `cliente` e `produto` em texto.
- [ ] Status só `Pendente`, `Processando`, `Finalizado`, nessa ordem.
- [ ] Mensagem com `correlation_id` igual ao id do pedido e `event_type` `OrderCreated`.
- [ ] Worker: Processando e, depois de 5 segundos, Finalizado.
- [ ] Health checks de API, banco e mensageria.

## Arquitetura

- [ ] Regra de negócio só no domínio e nos casos de uso.
- [ ] Falha esperada é `Resultado` com `ErroDeDominio` tipado. Nenhum `throw` nem `try/catch` para regra, validação, não encontrado, conflito ou sessão.
- [ ] Nenhum `Resultado` ignorado. Nenhum endpoint escolhendo status de erro.
- [ ] `Domain` sem pacote externo; `Application` sem `Infrastructure`.
- [ ] `Api` e `Worker` sem `DbContext` direto.
- [ ] Um contexto não usa classe interna de outro. Agregados se referenciam por id.
- [ ] Nada duplicado do que já existe em `Comum`.

## Código

- [ ] Domínio em português pelo glossário; termos de framework em inglês.
- [ ] Records imutáveis; ids tipados; `Nullable` sem supressão (`!`) para calar aviso.
- [ ] Tempo pelo `TimeProvider`; id por `Guid.CreateVersion7()` atrás do gerador injetado.
- [ ] Sem código morto, TODO, `Console.WriteLine`, `catch` vazio.
- [ ] Arquivo abaixo de 400 linhas.
- [ ] Nenhuma dependência nova sem motivo; nenhuma com licença comercial.

## Contrato

- [ ] JSON em `snake_case`; datas em ISO 8601 UTC; dinheiro com duas casas.
- [ ] Lista em array, totais nos headers.
- [ ] Erro em ProblemDetails com `trace_id`; validação com `errors` por campo.
- [ ] `docs/API.md` alterado no mesmo trabalho.

## Segurança

- [ ] `conta_id` só do token; recurso de outra conta responde 404.
- [ ] Tabela nova com `conta_id`, chave composta, query filter, RLS com `FORCE` e GRANT.
- [ ] Nenhum segredo em código, log ou teste. Log sem senha, sem token, com e-mail mascarado.
- [ ] Rota pública ou cara com rate limit.

## Mensageria e banco

- [ ] Mensagem pelo outbox, na mesma transação.
- [ ] Ack depois do commit; mensagem processada registrada junto do Finalizado.
- [ ] Erro vai para retry e DLQ; nada se perde.
- [ ] Migration nova (nunca editada), revisada, com `CHECK` repetindo a invariante.
- [ ] Tabela com schema explícito do contexto. Nada em `public`.

## Testes

- [ ] Os testes da matriz existem e passam.
- [ ] Endpoint novo tem integração e golden.
- [ ] Nenhum teste pulado, afrouxado ou dependente do relógio real.
