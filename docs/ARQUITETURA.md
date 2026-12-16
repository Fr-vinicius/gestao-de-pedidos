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
