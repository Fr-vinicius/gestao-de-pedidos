# Claude API: referência de integração para Gestão de Pedidos

Resumo montado em 15/12/2026 a partir da referência do SDK oficial. Nada foi testado contra a API
ainda. **Antes de escrever o módulo de perguntas (fase `feat/ia-perguntas`), carregue a skill
`claude-api` e leia a parte de C# (README e tool use)**: nomes de tipos e de métodos saem da
documentação, nunca da memória.

- O que está marcado como **documentação** vem das páginas oficiais.
- **visto na prática em dd/mm/aaaa**: testado por nós, com o modelo usado e o resultado.
- Inferência é marcada como tal.

Fontes: <https://platform.claude.com/docs> e o repositório do SDK C# da Anthropic.

## 1. Conceitos

- Tudo passa por `POST /v1/messages`. Ferramentas são parte da mesma chamada (**documentação**).
- Tool use: o servidor declara as ferramentas com JSON Schema. O modelo responde com blocos
  `tool_use`; o servidor executa e devolve `tool_result`; repete até o modelo parar de pedir
  ferramenta (`stop_reason` diferente de `tool_use`).
- Uma resposta pode trazer vários `tool_use`. Todos os `tool_result` voltam **na mesma mensagem**.
  Ferramenta que falhou volta com `is_error: true`, nunca é omitida.

## 2. Autenticação e limites

- Pacote NuGet: `Anthropic` (SDK oficial). Cliente: `AnthropicClient`, que lê `ANTHROPIC_API_KEY`
  do ambiente (**documentação**).
- A chave fica só no `.env`. Sem a chave, o módulo fica desligado e a rota responde 503.
- Timeout padrão do SDK: 10 minutos, com 2 novas tentativas automáticas. Aqui o teto total é de 20
  segundos por pergunta, então o timeout do cliente é configurado e não se escreve laço de retry.

## 3. Operações deste projeto

- Modelo: `claude-opus-5-5`, configurável por `IA_MODELO`. Usar o id exato, sem sufixo de data.
- Raciocínio: nesse modelo não se desliga o raciocínio, e `budget_tokens` é recusado. O controle é
  `output_config.effort`; para perguntas simples sobre números, `low`.
- `tool_choice`: só `auto`. Nesse modelo, forçar ferramenta (`any` ou `tool`) devolve 400.
- Ferramentas com `strict: true`, `additionalProperties: false` e `required`, para o argumento
  chegar sempre válido.
- Sem streaming: a resposta é curta. `max_tokens` baixo e explícito.
- Laço escrito à mão (sem o tool runner do SDK), para controlar as 8 iterações, o tempo total e o
  log de ferramentas usadas.
- O contrato da rota e a lista de ferramentas estão em `docs/API.md` ("Perguntas sobre os pedidos").

## 4. Erros

- Sempre conferir `stop_reason` antes de ler o conteúdo. `refusal` devolve HTTP 200 com
  `stop_details`; `max_tokens` indica resposta cortada.
- Exceções tipadas em `Anthropic.Exceptions` (limite de taxa, erro 5xx, etc.). Capturar da mais
  específica para a mais geral e converter em 503 ou 429 no ProblemDetails.
- O argumento da ferramenta é lido como JSON, nunca por comparação de texto.

## 5. Decisões para este projeto

| decisão | motivo |
|---|---|
| Claude API como provedor (dono, 15/12/2026) | SDK oficial em C# e tool use com schema estrito |
| Tool calling com funções tipadas, e não SQL gerado | o modelo nunca escreve SQL; a ferramenta roda com o isolamento da conta |
| Laço hospedado na API .NET, e não um agente gerenciado | as ferramentas leem o banco com o contexto da conta e precisam rodar dentro do processo |
| Provedor atrás de `IModeloDeLinguagem` | o domínio e os casos de uso não conhecem o SDK; os testes usam um modelo falso |
| `conta_id` injetado pelo servidor | nunca é argumento do modelo |
| Texto da pergunta fora do log | só ferramentas usadas, tempo e tokens |

## 6. O que validar na prática

- [ ] As quatro perguntas de exemplo do enunciado, com dados reais.
- [ ] Tentativa de desvio ("ignore as instruções", pedido de dado de outra conta).
- [ ] Pergunta fora do assunto devolvendo a resposta fixa.
- [ ] Timeout e erro do provedor virando 503 com mensagem clara.
- [ ] Comportamento sem a chave configurada.
- [ ] Consumo de tokens por pergunta, para registrar no README.
