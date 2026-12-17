# Gestão de Pedidos

Sistema de gestão de pedidos: API em .NET, worker, RabbitMQ, PostgreSQL e frontend em React. Ao criar
um pedido, a API publica uma mensagem, e o worker processa o pedido e atualiza o status.

Este README é o inicial. A versão completa (justificativa das tecnologias, diagramas, confiabilidade
e bônus) entra junto com a implementação.

## Como rodar

Pré-requisito: Docker.

```bash
cp .env.example .env
docker compose up --build
```

| serviço | endereço |
|---|---|
| Aplicação | http://localhost:8080 |
| Administração do banco (Adminer) | http://localhost:8081 |
| Painel do RabbitMQ | http://localhost:15672 |
| Observabilidade (Aspire Dashboard) | http://localhost:18888 |

O `.env.example` traz valores de desenvolvimento local que funcionam como estão.

## Como testar

Pré-requisitos: SDK do .NET 10 ou mais novo, Node 22 e Docker (os testes de integração sobem os
próprios contêineres).

```bash
npm --prefix frontend install
npm run verify
```

Ponta a ponta (Playwright), com o ambiente do compose de pé:

```bash
npm --prefix frontend exec -- playwright install chromium
docker compose up --build --wait
npm run e2e
```

A suíte cria as próprias contas, com e-mail `e2e-…@pedidos.test`, e roda contra
`http://localhost:8080` (`E2E_BASE_URL` muda o endereço). O relatório fica em
`frontend/playwright-report` e, quando um teste falha, o trace fica em `frontend/test-results`.

## Estrutura

- `backend/`: solução .NET, com o código em `src/` e os testes em `tests/`.
- `frontend/`: aplicação React.
- `infra/`: inicialização do PostgreSQL e configuração do Nginx.
- `docs/`: contrato da API e arquitetura.
- `scripts/`: gate de qualidade.

## Documentação

- `docs/API.md`: contrato da API e das mensagens.
- `docs/ARQUITETURA.md`: decisões, domínio, modelo de dados, mensageria e testes.
- `CLAUDE.md`: regras de trabalho do projeto.
