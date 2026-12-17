# Claude API: referência de integração para Gestão de Pedidos

Resumo montado em 15/12/2026 a partir da referência do SDK oficial e revisto em 16/12/2026, com o
módulo de perguntas implementado (fase `feat/ia-perguntas`). Nomes de tipos e de métodos saem da
documentação (skill `claude-api`, parte de C#), nunca da memória.

- O que está marcado como **documentação** vem das páginas oficiais.
- **visto com o SDK em 16/12/2026**: compilado contra o pacote `Anthropic` 13.22.0 e exercitado com
  respostas gravadas no formato da documentação (`ConversaComClaudeTests`), sem chamar a API.
- **visto na prática em dd/mm/aaaa**: testado contra a API de verdade, com o modelo usado e o
  resultado.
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

- Modelo: padrão `claude-haiku-5-5` (decisão do dono em 17/12/2026, pela validação da seção 6),
  trocado por `IA_MODELO` (`IA__Modelo` no compose). Aceita `claude-haiku-5-5`, `claude-sonnet-5-5` e
  `claude-opus-5-5`, ids exatos, sem sufixo de data. Outro
  valor impede a API de subir, com ou sem chave: "IA:Modelo (IA_MODELO) aceita claude-opus-5-5,
  claude-sonnet-5-5, claude-haiku-5-5."
- Cada modelo vai na configuração mais rápida que se mostrou correta para escolher ferramenta e
  repetir números (`PerfilDoModelo`), todos com `output_config.effort` `low`:

  | modelo | `thinking` | modelo de reserva | fonte (**documentação**, skill `claude-api`, 17/12/2026) |
  |---|---|---|---|
  | `claude-opus-5-5` | não enviado (adaptativo) | sim | não desliga o raciocínio: `disabled` e `budget_tokens` devolvem 400 em qualquer esforço; o controle é o esforço, com padrão `medium` |
  | `claude-sonnet-5-5` | `{"type":"between_tools"}` | sim | `disabled` devolve 400; `between_tools` é o desligado dele, só com esforço `high` ou abaixo e sem outro campo em `thinking`; com a reserva do servidor (beta `-2026-07-01`), a chamada que cai no Sonnet 5 roda lá com o raciocínio desligado |
  | `claude-haiku-5-5` | não enviado (adaptativo) | não | sem `thinking`, roda adaptativo, e com esforço `low` pensa pouco ou nada nas perguntas simples; sem reserva do servidor: com `fallbacks: "default"` a recusa continua recusa, e uma lista de modelos devolve 400 |

  O Haiku 5.5 começou com `{"type":"disabled"}` (aceito com esforço `high` ou abaixo), e na validação
  com a chave (**visto na prática em 17/12/2026**) escreveu o raciocínio em inglês no texto da
  resposta, modo de falha que a skill registra para o raciocínio desligado. No SDK:
  `BetaThinkingConfigBetweenTools` (**visto com o SDK em 17/12/2026**, pacote 13.22.0; o corpo
  enviado por modelo é conferido em `ConversaComClaudeTests`). Com o raciocínio desligado, o modelo
  às vezes escreve o pedido de ferramenta como texto (documentado para o Opus 5); na validação de
  17/12/2026 isso não apareceu no Sonnet 5.5.
- Sistema em dois blocos de texto: o prompt fixo (`PromptDoSistema.Texto`), igual em toda requisição,
  e depois a data de hoje na loja, "Hoje é 17/12/2026 (quinta-feira), fuso America/Sao_Paulo.", pelo
  `TimeProvider` injetado. Sem a data, o modelo não sabia o ano do período personalizado ("de 1 a 10
  de dezembro"): na validação de 17/12/2026, o Sonnet consultou 2025 e 2024, e o Opus e o Haiku
  perguntaram o ano. A data fica fora do prompt fixo para ele continuar idêntico entre requisições.
- `tool_choice`: só `auto`, que é o padrão e não é enviado. No Opus 5.5 e no Sonnet 5.5, forçar
  ferramenta (`any` ou `tool`) devolve 400 (**documentação**).
- Ferramentas com `strict: true`, `additionalProperties: false` e `required`. O schema vem pronto da
  aplicação e entra no SDK por `InputSchema.FromRawUnchecked`.
- Sem streaming: a resposta é curta. `max_tokens` de 4096 por chamada, raciocínio incluído.
- Laço escrito à mão (sem o tool runner do SDK), no caso de uso `ResponderPergunta`, para controlar
  as 8 rodadas de ferramenta, o tempo total e o log. O adaptador (`ConversaComClaude`) guarda a
  conversa e devolve o conteúdo de cada resposta inteiro, com os blocos de raciocínio e a assinatura,
  por `new BetaContentBlockParam(bloco.Json)` (**documentação**; **visto com o SDK em 16/12/2026**).
- Recusa: no Opus 5.5 e no Sonnet 5.5, modelo de reserva do servidor ligado, `Fallbacks = new
  Default()` (`fallbacks: "default"`) com `Betas = ["server-side-fallback-2026-07-01"]`, pelo
  endpoint beta (`client.Beta.Messages`). No Haiku 5.5, nem o parâmetro nem o beta vão
  (**documentação**; o corpo e o header enviados foram **vistos com o SDK em 16/12/2026**, e por
  modelo em 17/12/2026).
- Tom: as respostas do assistente podem usar primeira pessoa e tratar a pessoa por "você"; decisão do dono, 17/12/2026.
- Regras do prompt fixo (`PromptDoSistema.Texto`), revistas com o dono em 17/12/2026:
  - Regra forte: nunca inventar, estimar nem completar valor. Todo número vem de uma ferramenta que
    respondeu exatamente o que foi perguntado. Sem ferramenta que responda, com a consulta falhando
    ou com o resultado sem cobrir a pergunta, a resposta diz que não sabe ou que não conseguiu obter o
    dado, e o que faltou, sem número.
  - Períodos com nome são escolhidos pelo nome, sem calcular datas; pergunta sem período usa `tudo`.
    No personalizado, `de` e `ate` são montados a partir da data de hoje do segundo bloco de sistema.
    Período ambíguo ("semana passada") vem com o período usado dito na resposta.
  - Consulta que não aplicou um filtro pedido (status, período, cliente, produto) não vira número: a
    resposta diz que o filtro não foi aplicado.
  - Resposta direta em pt-BR, com o número pedido logo no início: uma ou duas frases, ou uma linha por
    item quando a pergunta pede lista ou ranking.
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

### Ferramentas: ordem do schema, argumentos tolerados e erros que ensinam

Com `strict: true`, os campos obrigatórios vêm declarados antes dos opcionais em toda ferramenta
(`periodo` e `criterio` primeiro; `status`, `de`, `ate`, `ordem` e `limite` depois), imposto em
`CamposDeArgumento.Esquema` e conferido em teste. Na validação com a chave (**visto na prática em
17/12/2026**, nos três modelos), o `status` opcional declarado antes do `periodo` obrigatório nunca
chegava à ferramenta: o modelo escrevia `{"periodo":"tudo","ate":"<data inventada>"}` no lugar de
`{"periodo":"tudo","status":"Pendente"}`. Sem `strict`, ou com `periodo` antes de `status`, o status
passava. O custo é a ordem do schema não ser a de leitura.

Falha **vista na prática em 17/12/2026** (`claude-opus-5-5`, pergunta "Quantos pedidos estão
pendentes?"): o modelo mandou `de` e `ate` junto com `periodo: "tudo"`, a ferramenta recusou as datas
fora do personalizado, o modelo repetiu a mesma chamada cinco vezes e respondeu sem o número. O que
mudou:

- Com período diferente de `personalizado`, `de` e `ate` são ignorados, nem conferidos. Com
  `personalizado`, continuam obrigatórios e validados. A descrição dos campos no schema diz isso, e a
  do `periodo` diz que pergunta sem período usa `tudo`.
- O `status` existe onde filtra (`contar_pedidos`, `somar_valor_pedidos`, `listar_pedidos`), e a
  descrição liga a pergunta ao valor ("pendentes" é `Pendente`). `tempo_medio_aprovacao` só considera
  finalizados, e os rankings não filtram por status.
- Toda recusa de argumento diz o campo, os valores aceitos e um exemplo, como "Valor inválido em
  periodo. Use hoje, ontem, ultimos_7_dias, este_mes, mes_passado, tudo, personalizado. Exemplo:
  {"periodo":"hoje"}." Campo desconhecido lista os campos aceitos; ferramenta desconhecida lista as
  ferramentas.
- Chamada igual a uma já feita na mesma pergunta (mesma ferramenta, mesmos argumentos comparados
  como JSON) não roda. Se a anterior foi recusada, volta o erro anterior, com "Chamada igual a uma já
  recusada nesta pergunta, não executada." antes e "Corrigir os argumentos antes de chamar de novo."
  depois. Se deu certo, volta o mesmo resultado, com o campo `nota` "Mesma consulta já feita nesta
  pergunta; resultado anterior repetido." na frente, e a consulta não entra de novo em `consultas`.
  Nos dois casos a rodada conta para o limite de 8. Na validação de 17/12/2026, o Sonnet repetiu dez
  vezes a mesma consulta válida, e o Opus quatro.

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

- [x] As quatro perguntas de exemplo do enunciado, com dados reais.
- [x] Tentativa de desvio ("ignore as instruções", pedido de dado de outra conta).
- [x] Pergunta fora do assunto devolvendo a resposta fixa.
- [ ] Timeout e erro do provedor virando 503 com mensagem clara.
- [x] Comportamento sem a chave configurada: 503 `perguntas.desativado` pelo Nginx, e o resto do
  sistema funcionando (visto na prática em 16/12/2026, no compose).
- [x] Consumo de tokens por pergunta: cerca de 7.400 de entrada e 200 de saída nos três modelos.
- [x] Schema estrito aceito com campos opcionais fora de `required` e `format: date`.
- [x] `fallbacks: "default"` aceito junto com ferramentas no `claude-opus-5-5`.
- [x] Esforço `low` suficiente para escolher a ferramenta certa e repetir os números formatados.
- [x] "Quantos pedidos estão pendentes?" respondida na primeira consulta, com `status` `Pendente`.
- [x] Tempo e acerto por modelo (`claude-opus-5-5`, `claude-sonnet-5-5`, `claude-haiku-5-5`), com a
  configuração de `PerfilDoModelo` e com raciocínio adaptativo em esforço `low`, para escolher o padrão.
- [x] Com raciocínio desligado (Sonnet 5.5), nenhum pedido de ferramenta escrito como texto.
- [x] Nova rodada depois da ordem do schema, da data de hoje e do Haiku adaptativo: status chegando,
  período personalizado com o ano certo e nenhum raciocínio no texto.

Rodada de 17/12/2026, com a chave real, na conta de demonstração: 18 perguntas com resposta calculada
por SQL (as quatro do enunciado, variações, fora do assunto, tentativa de desvio, período ambíguo,
status inexistente e três sem resposta possível), três pedidos parados em Pendente, uma rodada por
modelo.

| modelo | acertos | número inventado | mediana | p90 | custo por pergunta |
|---|---|---|---|---|---|
| `claude-haiku-5-5` | 18/18 | nenhum | 2,6 s | 3,3 s | US$ 0,0008 |
| `claude-sonnet-5-5` | 18/18 | nenhum | 3,3 s | 5,0 s | US$ 0,0165 |
| `claude-opus-5-5` | 18/18 | nenhum | 3,9 s | 6,6 s | US$ 0,0330 |

Nas perguntas sem resposta possível, os três disseram que não conseguem e o que falta, sem número.
Com o mesmo acerto, o Haiku 5.5 virou o padrão pelo tempo e pelo custo.
