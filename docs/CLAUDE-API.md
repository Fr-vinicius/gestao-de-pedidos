# Claude API: referência de integração para Gestão de Pedidos

Resumo montado em 15/12/2026 a partir da referência do SDK oficial e revisto em 16/12/2026, com o
módulo de perguntas implementado (fase `feat/ia-perguntas`). Nomes de tipos e de métodos saem da
documentação (skill `claude-api`, parte de C#), nunca da memória.

- O que está marcado como **documentação** vem das páginas oficiais.
- **visto com o SDK em 16/12/2026**: compilado contra o pacote `Anthropic` 13.22.0 e exercitado com
  respostas gravadas no formato da documentação (`ConversaComClaudeTests`), sem chamar a API.
- **visto na prática em dd/mm/aaaa**: testado contra a API de verdade, com o modelo usado e o
  resultado. Nada ainda: o projeto não tem chave configurada.
- Inferência é marcada como tal.

Fontes: <https://platform.claude.com/docs> e o repositório do SDK C# da Anthropic.

## 1. Conceitos

- Tudo passa por `POST /v1/messages`. Ferramentas são parte da mesma chamada (**documentação**).
- Tool use: o servidor declara as ferramentas com JSON Schema. O modelo responde com blocos
  `tool_use`; o servidor executa e devolve `tool_result`; repete até o modelo parar de pedir
  ferramenta (`stop_reason` diferente de `tool_use`).
- Uma resposta pode trazer vários `tool_use`. Todos os `tool_result` voltam **na mesma mensagem**.
  Ferramenta que falhou volta com `is_error: true`, nunca é omitida (**documentação**; o formato
  enviado foi **visto com o SDK em 16/12/2026**).

## 2. Autenticação e limites

- Pacote NuGet: `Anthropic` 13.22.0 (SDK oficial, Apache-2.0), só em `Pedidos.Infrastructure`.
  Cliente: `AnthropicClient` (**documentação**).
- A chave fica só no `.env` (`ANTHROPIC_API_KEY`) e é passada ao cliente pela configuração. Sem a
  chave, o cliente nem é criado: o módulo fica desligado, `POST /analytics/ask` responde 503 e
  `GET /analytics/ask/status` responde `{ "ativo": false }`, sem chamada ao provedor.
- Timeout padrão do SDK: 10 minutos, com 2 novas tentativas automáticas (**documentação**). Aqui o
  teto total é de 20 segundos por pergunta: o cliente nasce com `Timeout` de 20 segundos, cada
  chamada é cancelada quando o que sobra do teto acaba, e não há laço de retry no código. Tempo
  esgotado chega como `OperationCanceledException` (**visto com o SDK em 16/12/2026**).

## 3. Operações deste projeto

- Modelo: `claude-opus-5-5`, configurável por `IA_MODELO` (`IA__Modelo` no compose). Id exato, sem
  sufixo de data.
- Raciocínio: nesse modelo não se desliga o raciocínio, e `budget_tokens` é recusado
  (**documentação**). O campo `thinking` não é enviado; o controle é `output_config.effort`, `low`
  para estas perguntas (`OutputConfig = new BetaOutputConfig { Effort = Effort.Low }`).
- `tool_choice`: só `auto`, que é o padrão e não é enviado. Nesse modelo, forçar ferramenta (`any`
  ou `tool`) devolve 400 (**documentação**).
- Ferramentas com `strict: true`, `additionalProperties: false` e `required`. O schema vem pronto da
  aplicação e entra no SDK por `InputSchema.FromRawUnchecked`.
- Sem streaming: a resposta é curta. `max_tokens` de 4096 por chamada, raciocínio incluído.
- Laço escrito à mão (sem o tool runner do SDK), no caso de uso `ResponderPergunta`, para controlar
  as 8 rodadas de ferramenta, o tempo total e o log. O adaptador (`ConversaComClaude`) guarda a
  conversa e devolve o conteúdo de cada resposta inteiro, com os blocos de raciocínio e a assinatura,
  por `new BetaContentBlockParam(bloco.Json)` (**documentação**; **visto com o SDK em 16/12/2026**).
- Recusa: modelo de reserva do servidor ligado, `Fallbacks = new Default()` (`fallbacks: "default"`)
  com `Betas = ["server-side-fallback-2026-07-01"]`, pelo endpoint beta (`client.Beta.Messages`)
  (**documentação**; o corpo e o header enviados foram **vistos com o SDK em 16/12/2026**).
- O contrato da rota e a lista de ferramentas estão em `docs/API.md` ("Perguntas sobre os pedidos").

## 4. Erros

- Sempre conferir `stop_reason` antes de ler o conteúdo. `refusal` devolve HTTP 200 com
  `stop_details`; `max_tokens` indica resposta cortada (**documentação**). Aqui: `end_turn` e
  `stop_sequence` são resposta; `tool_use` com bloco de ferramenta é rodada; `refusal` vira a
  resposta fixa; `max_tokens` e `model_context_window_exceeded` são resposta cortada (503), mesmo com
  `tool_use` no conteúdo; qualquer outro fim é tratado como falha do provedor.
- Exceções tipadas em `Anthropic.Exceptions`. O adaptador captura `AnthropicApiException` (com o
  status) e depois `AnthropicException`, e as converte em 503 (`perguntas.provedor_indisponivel`),
  inclusive o 429 do provedor. O 429 da rota é só o limite de perguntas do usuário.
- O argumento da ferramenta é lido como JSON, campo a campo, nunca por comparação de texto.

## 5. Decisões para este projeto

| decisão | motivo |
|---|---|
| Claude API como provedor (dono, 15/12/2026) | SDK oficial em C# e tool use com schema estrito |
| Tool calling com funções tipadas, e não SQL gerado | o modelo nunca escreve SQL; a ferramenta roda com o isolamento da conta |
| Laço hospedado na API .NET, e não um agente gerenciado | as ferramentas leem o banco com o contexto da conta e precisam rodar dentro do processo |
| Provedor atrás de `IModeloDeLinguagem` | o domínio e os casos de uso não conhecem o SDK; os testes usam um modelo falso |
| `conta_id` injetado pelo servidor | nunca é argumento do modelo |
| Texto da pergunta fora do log | só ferramentas usadas, voltas, tempo e tokens |

## 6. O que validar na prática

Itens que dependem da chave real. O comportamento do lado do servidor (limites, 503, 429, isolamento,
argumento inválido) já está coberto pelos testes com o modelo falso.

- [ ] As quatro perguntas de exemplo do enunciado, com dados reais.
- [ ] Tentativa de desvio ("ignore as instruções", pedido de dado de outra conta).
- [ ] Pergunta fora do assunto devolvendo a resposta fixa.
- [ ] Timeout e erro do provedor virando 503 com mensagem clara.
- [x] Comportamento sem a chave configurada: 503 `perguntas.desativado` pelo Nginx, e o resto do
  sistema funcionando (visto na prática em 16/12/2026, no compose).
- [ ] Consumo de tokens por pergunta, para registrar no README.
- [ ] Schema estrito aceito com campos opcionais fora de `required` e `format: date`.
- [ ] `fallbacks: "default"` aceito junto com ferramentas no `claude-opus-5-5`.
- [ ] Esforço `low` suficiente para escolher a ferramenta certa e repetir os números formatados.
