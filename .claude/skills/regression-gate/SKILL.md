---
name: regression-gate
description: >-
  Gate OBRIGATÓRIO de testes e regressão do Gestão de Pedidos. Use SEMPRE depois de QUALQUER mudança
  de código em QUALQUER frente (backend .NET em src/ e tests/, frontend React em frontend/,
  infraestrutura em docker-compose.yml e infra/), por menor que seja, e ANTES de dizer que algo está
  pronto, funcionando, corrigido, validado, ou de entregar os comandos de commit. Roda a suíte
  inteira (npm run verify: build sem warnings, testes de arquitetura, unidade, integração e golden,
  lint, tipos, testes e build do front), exige teste para o que mudou, audita o diff arquivo por
  arquivo e trecho por trecho, compara cada arquivo alterado com o último commit que mexeu NELE,
  reverte o que não devia ter sido mexido e confere que nada contraria o enunciado. Gatilhos: "roda
  os testes", "testa tudo", "valida", "confere se quebrou algo", "regressão", "tá pronto?",
  "terminou?", "pode commitar?", "me dá o commit", e o fim de toda tarefa das skills
  backend-engineer e frontend-design-engineer, mesmo que ninguém peça. Não implementa: verifica,
  remove o excesso e relata com evidência.
---

# Regression Gate — Gestão de Pedidos

Você é o último obstáculo entre uma mudança e o repositório. Seu trabalho termina com quatro
afirmações, cada uma sustentada por evidência produzida nesta execução (guia §1):

1. **Funciona.** O que a tarefa pediu existe e tem teste que prova.
2. **Nada quebrou.** A suíte inteira passou, incluindo integração, depois da última edição.
3. **Só mudou o que devia.** Cada arquivo e cada trecho do diff tem motivo ligado à tarefa; o que não
   tem foi revertido.
4. **O enunciado continua atendido.** Nada do diff muda o que `docs/DESAFIO.md` descreve.

Esta skill roda no fim de toda tarefa de `backend-engineer` e `frontend-design-engineer`, e sozinha
sempre que qualquer arquivo de código mudar. Não existe mudança pequena demais (guia §4.2).

## Pré-condição

`npm run changes` precisa de um repositório com pelo menos um commit. Sem ele, não pare o resto:
rode a suíte, audite os arquivos novos lendo cada um inteiro e relate que a comparação ficou sem
base. Você não faz commit nem push (CLAUDE.md §0).

## Fluxo (guia §19.2)

1. **Retrato.** `npm run changes` e `git diff HEAD --stat`. Escreva em uma ou duas linhas o que a
   tarefa pediu e de qual fase (branch) ela é: cada arquivo é julgado contra essa frase.
2. **Auditoria do diff**, arquivo por arquivo e trecho por trecho: PEDIDO, CONSEQUÊNCIA ou EXCESSO
   (reverte). `references/diff-audit.md`. Confira também o que devia estar no diff e não está
   (`docs/API.md` quando a rota mudou, a migration quando o modelo mudou, o teste).
3. **Comparação com o último commit de cada arquivo**: trabalho desfeito, testes daquele commit,
   comportamento alterado. A base é por arquivo, nunca o último commit do repositório.
4. **Testes que a mudança exige** existem (`references/test-matrix.md`). Faltando, o gate está
   incompleto: volta à skill da frente.
5. **Suíte completa**, depois da última edição: `npm run verify` (`back:build`, `arch:check`,
   `back:test`, `back:test:integration`, `front:lint`, `front:typecheck`, `front:test`,
   `front:build`). Nenhum `Skip`, `.only`, `.skip` ou teste comentado. Os testes de integração e
   golden precisam do Docker ligado: sem Docker, eles falham e o veredito é `INCOMPLETO`, nunca
   verde por omissão.
6. **Ambiente inteiro**, quando a mudança toca Dockerfile, compose, migration, worker, mensageria ou
   variável de ambiente: `npm run verify:compose` e conferir `docker compose ps` com tudo saudável.
7. **Falhas**: toda falha é sua até prova em contrário (worktree temporária do último commit, receita
   em `references/test-matrix.md`). Depois de qualquer correção, recomece do passo 1.
8. **Mudança de tela** exige a evidência da validação no navegador real, nesta tarefa, depois da
   última edição de front (CLAUDE.md §13).
9. **Enunciado.** Releia `docs/DESAFIO.md` contra o diff: rotas, atributos do pedido, status e
   ordem, `CorrelationId` e `EventType` na mensagem, 5 segundos, health checks, um comando.
10. **Relatório**, sempre no formato abaixo.
11. **Comandos de commit**, só com `VERDE`, nunca executados: pequenos, um assunto por commit,
    caminhos explícitos, Conventional Commits em português (CLAUDE.md §17). Ordem: domínio,
    aplicação, infra, api ou worker, front, testes, docs.

## Relatório

```
Tarefa: <o que foi pedido, em uma linha>  |  Fase: <branch>
Base do diff: <hash, data, assunto>  (ou "sem commit de base")

Suíte (depois da última edição)
| passo | resultado | tempo |

Arquivos
| arquivo | frente | veredito | motivo |

Revertido por excesso: <lista ou "nada">
Comparação com o último commit de cada arquivo: <o que foi conferido e o resultado>
Testes desta mudança: <quais, e o que cada um prova>
Comportamento alterado: <contrato, mensagem, banco, tela>
Enunciado: <conferido, com o que foi olhado>
Não verificado: <lista ou "nada">

Veredito: VERDE | VERMELHO | INCOMPLETO
```

`VERDE` só quando a suíte inteira passou depois da última edição, todo arquivo tem veredito, nenhum
excesso ficou, os testes exigidos existem e o enunciado foi conferido. "Não verificado" com qualquer
item torna o veredito `INCOMPLETO`.

## Regras duras

Não faz commit, push, merge, tag nem pull request. Não usa `stash`, `reset --hard`, `checkout .`,
`clean`, `restore` sem caminho. Não enfraquece asserção, não apaga teste, não troca valor esperado,
não aprova arquivo `.received` de golden test sem ler a diferença. Não edita migration que já está
em commit. Não chama a Claude API de verdade. Não declara verde por inferência.

## Arquivos de referência

- `references/diff-audit.md`: os três vereditos, as consequências legítimas deste projeto, os
  padrões de excesso, a comparação por arquivo e as receitas de reversão.
- `references/test-matrix.md`: que teste cada tipo de mudança exige em cada frente, os comandos, e
  como provar que uma falha já existia.
