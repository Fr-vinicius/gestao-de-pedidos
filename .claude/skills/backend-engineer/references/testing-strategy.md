# Estratégia de testes do backend

A tabela de níveis e a lista dos 14 testes de integração obrigatórios estão em
`docs/ARQUITETURA.md` ("Testes"). A matriz "mudou X, exige teste Y" está em
`.claude/skills/regression-gate/references/test-matrix.md`. Aqui fica o como.

Ferramentas: xUnit, Shouldly, NetArchTest, Testcontainers, Verify. Nomes de teste em português,
dizendo o comportamento: `Pedido_pendente_vai_para_processando`,
`Mesma_chave_com_corpo_diferente_devolve_422`.

## Unidade do domínio (`backend/tests/Pedidos.Domain.Tests`)

Sem dublê, sem I/O. O relógio é um parâmetro (`agora`). Para o agregado `Pedido`: cada transição
válida, cada inválida (Pendente direto para Finalizado, voltar de Finalizado), a repetida (não gera
evento nem linha de histórico), e os eventos gerados. Para objetos de valor: válidos, inválidos e
igualdade por valor (`Dinheiro` recusa mais de duas casas, sem arredondar).

## Aplicação (`backend/tests/Pedidos.Application.Tests`)

Portas trocadas por objetos simples em memória (repositórios falsos) e `FakeTimeProvider`. Cobre o
caso de uso: sucesso, cada erro de negócio, e que nada foi gravado quando falha. A espera de 5
segundos do `ProcessarPedido` avança pelo relógio falso, nunca por espera real.

## Integração (`backend/tests/Pedidos.IntegrationTests`)

Dependências reais, isoladas e descartáveis: Postgres e RabbitMQ sobem por Testcontainers, com as
migrations aplicadas do zero. A pasta `Suporte/` concentra a fábrica (`ApiFactory`, sobre
`WebApplicationFactory<Program>`), a criação de contas e tokens de teste e as esperas por condição.
Todo teste novo reaproveita o que está ali; não crie fábrica paralela.

Casos obrigatórios por endpoint: sucesso; 400 de validação com `errors` por campo; 401 sem token;
404 para recurso de outra conta; cada erro documentado em `docs/API.md`. Em POST que cria: mesma
chave com mesmo corpo, com corpo diferente e sem a chave.

Mensageria: espere por condição com tempo limite (o pedido chegou a Finalizado, a mensagem chegou à
DLQ). Nunca `Thread.Sleep`. O teste do worker interrompido derruba o consumidor durante a espera e
sobe outro.

Isolamento: sempre com duas contas. O teste de RLS abre conexão com `pedidos_app` e roda SQL sem
filtro.

## Arquitetura (`backend/tests/Pedidos.ArchitectureTests`)

NetArchTest sobre os assemblies, ancorado na classe `ReferenciaDoAssembly` de cada projeto. Toda
regra de dependência de CLAUDE.md §4 tem um teste. Ao criar uma regra, prove uma vez que o teste
falha com uma violação de verdade antes de confiar nele.

## Golden (`backend/tests/Pedidos.GoldenTests`)

Verify grava o JSON aprovado em `.verified.json` e compara a cada execução. Cobre as respostas da
API, a sequência do histórico de status e o fluxo de perguntas com o modelo falso. Campos que variam
(ids, datas, `trace_id`) são fixados pelo relógio e pelo gerador de id injetados, ou mascarados pelo
Verify. `.received.*` nunca é versionado.

## Claude API nos testes

Nunca chamada de verdade. O modelo falso (`ModeloDeRoteiro`, em
`backend/tests/Pedidos.IntegrationTests/Suporte`, compilado também nos testes da aplicação e nos golden)
segue um roteiro fixo por pergunta: ferramentas pedidas, resposta, recusa, corte ou falha, e grava o
que recebeu em cada volta. O adaptador da Claude API é testado com o SDK de verdade e o HTTP trocado
por respostas gravadas (`ConversaComClaudeTests`); a `ApiFactory` sobe sempre sem chave.

## Bug

Primeiro o teste que reproduz e falha. Depois a correção. O relatório diz qual teste falhava.

## Depuração

De dentro de `backend/`: `dotnet test <projeto> --filter "FullyQualifiedName~<Nome>" --logger "console;verbosity=detailed"`.
Contêiner de teste que não sobe: confira se o Docker está ligado antes de mexer no teste.
