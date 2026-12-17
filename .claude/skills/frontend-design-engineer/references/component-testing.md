# Teste funcional de componentes

O que exercer em cada tipo de componente, no navegador real (gate obrigatório) e no teste
automatizado (Vitest com Testing Library e MSW). A matriz "mudou X, exige teste Y" está em
`.claude/skills/regression-gate/references/test-matrix.md`.

## Em todo elemento interativo

- Alcança por Tab, na ordem visual. Foco visível com o anel de foco (`--focus-ring`).
- Ativa por teclado (Enter e espaço em botão; Esc fecha o que abre).
- Estados: repouso, hover, foco, pressionado, desativado, carregando.
- Nome acessível (rótulo, `aria-label` em botão só de ícone).
- Alvo de 44px no celular.
- Igual nos dois temas, sem valor literal de cor.

## Campos de texto (`TextField`)

Rótulo sempre visível acima, sem asterisco (o obrigatório vai no `aria-required`). Ajuda embaixo. Erro embaixo, em
`--danger`, ligado ao campo por `aria-describedby`, e só depois de sair do campo ou tentar enviar.
Limite de caracteres respeitado (nome até 120). Espaços nas pontas removidos. Colar texto longo. No
celular, texto de 16px para o navegador não dar zoom.

## Campo de dinheiro (`MoneyField`)

Digitar "24990" e ver "249,90". Colar "1.234,56" e "1234.56". Apagar tudo. Zero e negativo recusados
com "Valor deve ser maior que zero." Mais de duas casas recusado, sem arredondar. O valor enviado é
número. Teclado numérico no celular.

## Seletores (`Select`, `Combobox`)

Abrir por clique e por teclado. Setas navegam, Enter escolhe, Esc fecha sem escolher. Busca filtra e
mostra "Nenhum resultado" quando não acha. Lista longa rola dentro do menu. O menu não sai da tela em
390px. Na página de novo pedido: o seletor de produto mostra o preço ao lado do nome e preenche o
valor. Não há opção "Cadastrar": o texto digitado sem escolher é o valor do campo e vai em texto
(`cliente`, `produto`), e o backend usa o cadastro com esse nome ou cria um; escolher um item da lista
envia só o id (conferir o corpo na aba de rede: nunca os dois campos juntos). Texto igual ao nome de um
produto não preenche o valor. Digitar depois de escolher volta a ser texto. Com dois clientes de mesmo
nome cadastrados, digitar o nome mostra os dois, com a segunda linha diferente em cada um, e o pedido
sai com o id do escolhido; enviado em texto, o 422 reabre o seletor com os dois. A busca espera 500 ms
sem tecla: contar as requisições na aba de rede digitando devagar e depressa.

## Formulário de novo pedido

- "Criar pedido" desativado até o formulário estar completo (texto digitado sem escolher conta como
  preenchido); durante o envio, "Criando…"
  com spinner e sem segundo envio.
- Sem título de seção, ponto de completo, contagem de seções, "* obrigatório" nem asterisco no
  rótulo. Sem texto de aviso quando a busca do seletor não acha nada (a lista não abre).
- Nome igual ao de um cadastro da lista, digitado sem escolher a sugestão, vai em texto (`cliente`,
  não `cliente_id`) e cria um cadastro novo.
- Duplo clique e novo envio depois de erro de rede usam a **mesma** `Idempotency-Key` (conferir na
  aba de rede).
- Erro de validação da API cai no campo certo. Erro geral aparece no alerta do topo do card.
- Sucesso volta para a lista, mostra "Pedido criado" e abre o pedido no painel lateral: a lista entra
  com fade, o painel desliza da direita, a linha nova entra destacada e se apaga em 1,5s. Fechar o
  painel faz o caminho inverso. Com prefers-reduced-motion, nada se move.
- Sair com dado preenchido pede confirmação dentro da página.
- Em 390px, uma coluna e rodapé fixo na base.

## Tabela de pedidos

É tabela em qualquer largura. Cabeçalho fixo. Ordenação por coluna, com indicação do sentido. Linha
inteira clicável, e também por teclado. Valor alinhado à direita, com números tabulares. Em 390px
mostra pedido, cliente, valor e status, e rola de lado dentro do próprio contêiner se precisar; a
página não rola de lado. Estados: esqueleto na primeira carga, conteúdo a 55% com "Atualizando…",
vazio com a ação, erro só no bloco. Busca sem resultado mostra o termo. Filtros e página ficam na URL.

## Painel de detalhe

Abre por cima da lista sem perder filtro nem rolagem. Mostra número, selo, dados e a linha do tempo
do histórico com data e hora de cada transição. Esc fecha e devolve o foco à linha. Setas trocam de
pedido. Abrir direto por `/pedidos/:id` funciona. Pedido de outra conta ou inexistente mostra "Pedido
não encontrado."

## Tempo real e toast

- Criar um pedido e ver a linha mudar de Pendente para Processando e Finalizado sem recarregar.
- Um toast por mudança, no canto inferior direito, acima da barra inferior no celular. Primeira linha
  "Pedido #A1B2C3 · Processando"; segunda com cliente e produto. Clicar abre o detalhe.
- Some em 5 segundos, pausa com o mouse em cima, no máximo 3 empilhados, o mais novo embaixo.
- `role="status"` e `aria-live="polite"` para status e sucesso; `role="alert"` para erro.
- Derrubar a conexão (parar a API ou bloquear a rota no navegador): aparece "Atualização em tempo
  real pausada. Consultando a cada 3 segundos.", a lista continua atualizando e a conexão volta
  sozinha.
- Com duas contas em janelas diferentes, o toast de uma não aparece na outra.

## Login e sessão

Senha com botão de mostrar. Erro genérico "E-mail ou senha incorretos." Bloqueio depois de 5
tentativas com a mensagem própria. Recarregar a página mantém a sessão pelo refresh. Sessão expirada
leva ao login com "Sessão expirada. Entrar novamente para continuar." Nada de token no
`localStorage` (conferir na aba de armazenamento).

## Modal e confirmação

Foco preso dentro enquanto aberto. Esc e clique fora fecham (menos durante envio). O foco volta para
quem abriu. A página atrás não rola.

## Perguntas sobre os pedidos

Os três exemplos clicáveis preenchem e enviam. As quatro perguntas do enunciado respondem com número
real. O bloco "Consultas usadas" abre e fecha. Sem chave configurada, o painel aparece desativado com
a explicação. Pergunta com mais de 300 caracteres é recusada no campo.

## Registro

Para cada tela: viewport, tema, o que foi feito, o que foi visto. O que não foi exercido entra como
"não validei".
