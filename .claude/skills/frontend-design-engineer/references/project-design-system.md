# Design system do projeto

Tokens, medidas, tipografia, telas, toast, números e tom de voz. A fonte de verdade dos valores é o código (`frontend/src/shared/styles/tokens.css`). Se este arquivo e o código divergirem, corrija os dois no mesmo trabalho.

Regras fixas: só tokens, nunca valor literal de cor, raio ou espaço. Borda no lugar de sombra. O status sempre aparece escrito. Toda tela nos dois temas e em 390px.

## Cor

Acento azul neon #1F51FF, com neutros puxados para o azul. A moldura do app (menu lateral e topbar) é escura nos dois temas, igual ao padrão do design system. Todos os pares abaixo passaram pela conta de contraste da WCAG: no mínimo 4,5:1 para texto e 3:1 para ícone, borda de campo e linha.

### Escala do azul

| token | valor | uso |
|---|---|---|
| blue-50 | #EEF5FF | fundo de destaque bem leve |
| blue-100 | #E0EBFF | fundo de seleção no claro |
| blue-200 | #C4D8FF | degrau de gráfico |
| blue-300 | #9CBDFF | degrau de gráfico, texto sobre fundo escuro grande |
| blue-400 | #6E9AFF | degrau de gráfico |
| blue-500 | #1F51FF | o acento |
| blue-600 | #1846F3 | hover do botão, texto azul no claro |
| blue-700 | #0C2DD5 | pressionado |
| blue-800 | #0611B5 | degrau mais forte de gráfico |
| blue-900 | #04008E | reserva |
| blue-950 | #020061 | reserva |

### Tokens por tema

| token | claro | escuro | uso |
|---|---|---|---|
| shell | #0B0F1C | #0B0F1C | menu lateral e topbar |
| shell-2 | #161B2B | #161B2B | hover dentro do menu |
| panel | #F5F7FB | #0E1220 | fundo do conteúdo |
| card | #FFFFFF | #151A2A | cards, modais, campos, linhas de tabela |
| sunken | #EEF1F7 | #1D2335 | busca, esqueleto, chips cinza |
| tray | #E8ECF4 | #0A0D18 | fundo que agrupa blocos |
| line | #DDE2EC | #262D42 | bordas e divisórias |
| line-strong | #8A93A6 | #5E6888 | borda de campo e caixa de marcar |
| ink | #0D1220 | #EEF1F8 | texto principal |
| muted | #5B6478 | #9BA3B8 | texto secundário, rótulos, placeholder |
| accent | #1F51FF | #4F78FF | anel de foco, linhas, ícones, chave ligada |
| accent-solid | #1F51FF | #1F51FF | botão primário com texto branco |
| accent-hover | #1846F3 | #1846F3 | hover do botão primário |
| accent-strong | #1846F3 | #8DAAFF | azul como texto: links e ações em texto |
| accent-soft | #E8EFFF | #16224F | linha selecionada, selo azul |
| success | #12A150 | #22C55E | ponto de status, preenchimento |
| success-strong | #0E7A3D | #4ADE80 | verde como texto |
| success-soft | #E6F6EC | #0F2A1B | fundo do selo verde |
| warning | #B07800 | #F5B400 | ícone de atenção |
| warning-strong | #8A5A00 | #F5C451 | âmbar como texto |
| warning-soft | #FFF4DB | #2E2410 | fundo do selo âmbar |
| danger | #C42A1E | #FF7A6B | erro como texto, ícone e borda |
| danger-solid | #C0271B | #C0271B | toast de erro, com texto branco |
| danger-soft | #FDECEA | #3A1512 | fundo de erro |
| info | #0891B2 | #22B8D6 | ícone informativo |
| info-strong | #0B6E82 | #5CD3EA | ciano como texto |
| info-soft | #E3F6FA | #0E2830 | fundo do selo ciano |

O informativo é ciano, e não azul, para não se confundir com o acento.

### Contraste conferido

| par | claro | escuro |
|---|---|---|
| ink sobre card | 18,7 | 15,3 |
| muted sobre card / sunken / tray | 5,9 / 5,2 / 5,0 | 6,9 / 6,2 / 7,7 |
| line-strong sobre card | 3,1 | 3,1 |
| accent sobre card | 5,7 | 4,5 |
| accent-strong sobre card / accent-soft | 6,5 / 5,7 | 7,7 / 6,8 |
| branco sobre accent-solid | 5,7 | 5,7 |
| branco sobre danger-solid | 5,9 | 5,9 |
| success-strong sobre success-soft | 4,9 | 8,8 |
| warning-strong sobre warning-soft | 5,4 | 9,4 |
| danger sobre danger-soft | 5,0 | 6,4 |
| info-strong sobre info-soft | 5,3 | 8,8 |

Limite que fica: o azul puro (#1F51FF) com texto branco passa em qualquer tamanho, então ele serve direto como botão. No escuro, o azul de linha e foco sobe para #4F78FF, porque o #1F51FF fica abaixo de 3:1 sobre o card escuro.

## Status do pedido

| status | selo | ponto |
|---|---|---|
| Pendente | warning-soft com warning-strong | warning |
| Processando | accent-soft com accent-strong | accent, pulsando (parado com prefers-reduced-motion) |
| Finalizado | success-soft com success-strong | success |

O status sempre aparece escrito. A cor sozinha não basta.

## Medidas

Espaço: 4, 8, 12, 16, 20, 24, 32 e 40px.

Raio: 4px em selos e caixa de marcar, 8px em botões e campos, 12px em cards, tabela, menus e alertas, 16px em modal e painel lateral, e redondo só no que é redondo (avatar, chave, ponto).

Alturas: campo e botão pequeno com 32px, botão médio com 36px, alvo de toque e botão grande com 44px. No celular, campo com 44px e texto de 16px para o iPhone não dar zoom.

Borda no lugar de sombra: card em repouso tem borda de 1px e nenhuma sombra. Sombra só no que flutua (menu, modal, painel lateral, toast).

Pontos de quebra: 768px (sem barra inferior, menu recolhido), 1200px (menu aberto, 248px) e 1440px (mais colunas). Conteúdo até 1280px. Tabela rola de lado dentro do próprio contêiner, a página nunca. Toda tela testada em 390px.

## Tipografia

Inter com fallback de sistema, números tabulares em tudo que é número.

| estilo | tamanho, peso, entrelinha | uso |
|---|---|---|
| num-lg | 28 · 400 · 36 | valor dos cards de contagem |
| title-page | 20 · 600 · 28 | título da página |
| title-section | 16 · 600 · 24 | título de modal e de bloco |
| body | 14 · 400 · 20 | texto, células, toast |
| body-strong | 14 · 600 · 20 | botões, valores em destaque |
| label | 13 · 500 · 18 | rótulos de campo |
| caption | 12 · 400 · 16 | ajuda, cabeçalho de tabela, selo |

## Telas e componentes

Moldura (`AppShell`): menu lateral e topbar na mesma faixa escura, com o painel de conteúdo recuado dentro dela. O `shared/ui` só desenha: a marca, a navegação, a conta, o caminho e a saída chegam por props, e quem liga a sessão à moldura é o `LayoutDoApp`.

- Menu lateral, de cima para baixo: a marca com o botão "Recolher menu" à direita; o bloco da conta (quadrado com as iniciais da conta em accent-soft, o nome da conta e, embaixo, o nome do usuário em caption muted); a navegação (Pedidos, Clientes, Produtos, Perguntas), com o item atual em accent-soft e `aria-current`; no pé, separado por uma linha, o cartão do usuário (círculo com a inicial em accent-solid, nome e e-mail com reticências), a chave de tema "Claro | Escuro" (`Segmented`, com sol e lua) e o "Sair" discreto, em muted.
- Recolhido, o menu mostra só os ícones, com o nome no `title` e para o leitor de tela: o bloco da conta vira o quadrado, o cartão vira o círculo, a chave de tema vira o botão de ícone e o "Sair" também. O botão leva `aria-expanded`. Começa aberto a partir de 1200px e recolhido abaixo disso; a escolha vale enquanto a página estiver aberta e não vai para o `localStorage`.
- Topbar: à esquerda o caminho da página em label ("Pedidos › Novo pedido"), tirado do `handle.titulo` das rotas; à direita o lugar da ação principal, que a página preenche com `AcaoDaPagina` (um botão primário). Sem ação, o lugar fica vazio.
- Painel de conteúdo: fundo panel, raio de 16px, borda de 1px line (no escuro, panel e shell têm tons próximos) e a moldura aparecendo em volta, 8px à direita e embaixo. Só o painel rola; o menu e a topbar ficam parados.
- Celular: sem menu lateral. A topbar mostra o caminho, a ação e o botão "Conta" (círculo com a inicial, 44px, `aria-expanded`), que abre o painel da conta logo abaixo dela: diálogo modal com o bloco da conta, o cartão do usuário, a chave de tema e "Sair", foco preso dentro, Esc, "Fechar" e clique fora fecham, e o foco volta ao botão. A navegação fica na barra inferior com os quatro itens, e o painel de conteúdo encosta nela, com 8px de cada lado.

Login e cadastro: formulário centralizado até 400px, senha com botão de mostrar, erro embaixo do campo. No cadastro, a senha tem de 8 a 128 caracteres; no login, só é obrigatória, como no backend, para a tela não contar a regra.

Pedidos: cabeçalho com título e botão "Novo pedido". Linha de cards com a contagem por status (Total, Pendentes, Processando, Finalizados), cada um filtrando a lista ao clicar. Busca e filtro de status. Tabela com número do pedido, cliente, produto, valor à direita, selo de status e data relativa ("há 2 min"). Ordena por qualquer coluna, cabeçalho fixo, densidade confortável de 48px, linha inteira clicável. No celular a lista continua tabela, como o enunciado pede (tabela responsiva): mostra pedido, cliente, valor e status, esconde produto e data, e rola de lado dentro do próprio contêiner se precisar. O número do pedido exibido (`#A1B2C3`) são os 6 últimos caracteres hexadecimais do id, em maiúsculas, calculados no frontend por uma função única. Não é campo da API.

Detalhe do pedido: painel lateral de 480px por cima da lista, sem perder filtros. Topo com número e selo, dados do pedido, e a linha do tempo do histórico de status com data e hora de cada transição. Esc fecha, setas trocam de pedido.

Novo pedido: página própria em /pedidos/novo, com o caminho "Pedidos › Novo pedido" na topbar, no formato de formulário em seções do protótipo.

- Cabeçalho do card com "Novo pedido" à esquerda e "* obrigatório" à direita.
- Cada seção é uma linha dividida por borda fina. À esquerda, o título da seção com um ponto verde quando ela está completa e uma frase curta em muted. À direita, os campos.
- Rótulo sempre visível acima do campo, asterisco em danger no obrigatório, texto de ajuda embaixo em caption muted, erro embaixo do campo em danger.
- Blocos internos (card dentro da seção, com borda e raio de 12px) agrupam o que é detalhe da seção.
- Rodapé fixo no fim do card com "2 de 3 seções completas" à esquerda, e "Cancelar" e "Criar pedido" à direita.

Seções:

| seção | descrição à esquerda | campos |
|---|---|---|
| Cliente | Quem fez o pedido. A lista mostra apenas os clientes desta conta. | Cliente * (select com busca). A lista mostra todos os clientes que casam com o texto, inclusive os de mesmo nome, cada um com uma segunda linha para diferenciar (e-mail, ou "Sem e-mail", e a data de cadastro). Escolher um item envia o id. Só quando nenhum cliente tem exatamente aquele nome a última opção é "Cadastrar \"Maria Souza\"", que envia o nome em texto e o cadastro nasce com o pedido. |
| Produto e valor | O que foi vendido e por quanto. | Produto * (select com busca, mostra o preço ao lado do nome, que também diferencia produtos de mesmo nome), com a mesma opção "Cadastrar \"Curso de Excel\"" só para nome que ainda não existe. Valor * em R$, preenchido com o preço do produto e editável, com a ajuda "Preço de cadastro: R$ 249,90." Em produto novo, o valor fica vazio e a ajuda diz "O valor do pedido vira o preço de cadastro." |
| Processamento | O que acontece depois da criação. | Bloco interno só de leitura com os três passos (Pendente → Processando → Finalizado), a frase "O processamento leva cerca de 5 segundos e o status muda sozinho na lista." e o aviso "Pedidos não podem ser editados depois de criados." |

Comportamento:

- Cada seletor guarda **ou** o id de um cadastro existente **ou** o nome de um cadastro novo, nunca os dois. No modelo, é uma união discriminada (`{ tipo: 'existente', id } | { tipo: 'novo', nome }`), e o mapper envia `cliente_id` ou `cliente` conforme o tipo. Digitar depois de escolher limpa a escolha.
- Nome que já existe nunca é enviado em texto pela tela: a pessoa escolhe na lista qual cadastro é, e vai o id. Homônimo novo só se cria nas telas de Clientes e de Produtos. Se a API ainda assim responder 422 de nome ambíguo (outro cadastro igual nasceu no meio do caminho), o seletor reabre com os candidatos da resposta e o erro "Mais de um cliente com esse nome. Selecionar o cliente na lista."
- A Idempotency-Key é gerada quando a página abre e é reaproveitada em qualquer reenvio, então dois cliques ou uma nova tentativa depois de erro de rede não criam pedido duplicado.
- "Criar pedido" fica desativado até as seções obrigatórias estarem completas, e durante o envio mostra "Criando…" com spinner.
- Erro de validação da API (ProblemDetails) cai no campo certo pelo nome. Erro geral aparece em um alerta no topo do card, e não só no toast.
- Sucesso volta para a lista, mostra o toast "Pedido criado" e abre o pedido novo no painel lateral, onde dá para acompanhar o status mudando.
- Sair com dados preenchidos pede confirmação dentro da página.
- No celular as duas colunas viram uma: título e descrição da seção em cima, campos embaixo, rodapé fixo na base da tela.

Cliente e produto: o mesmo formato em seções, com uma seção só (Identificação), dentro de um modal, porque os dois têm poucos campos. Botão desativado com "Salvando…" enquanto envia.

Clientes e produtos: as mesmas peças da lista de pedidos. Cada linha tem as ações Editar e Excluir. Excluir pede confirmação dentro da página ("Excluir cliente Maria Souza?"). Cadastro que tem pedido não é excluído, e o erro aparece no próprio diálogo: "Cliente com pedidos não pode ser excluído." Pedido não tem edição nem exclusão.

Pergunte sobre os pedidos: painel com campo de pergunta, três exemplos clicáveis e a resposta com os números destacados.

Estados obrigatórios em toda tela: primeira carga com esqueleto no formato do conteúdo; atualizando com o conteúdo antigo a 55% e "Atualizando…"; vazio com título, uma frase e a ação; erro dizendo o que houve e o que fazer, só no bloco que falhou. Abaixo de 300ms não aparece carregamento.

Ação destrutiva pede confirmação dentro da página, nunca com o confirm() do navegador.

## Toast

Canto inferior direito, acima da barra inferior no celular. Entra subindo 8px em 180ms. Some em 5 segundos, pausa com o mouse em cima, no máximo 3 empilhados, o mais novo embaixo.

Mudança de status: fundo shell, texto branco, ponto na cor do status. Primeira linha "Pedido #A1B2C3 · Processando", segunda linha com o cliente e o produto em texto secundário. Clicar abre o detalhe do pedido.

Sucesso de ação: fundo shell, texto no particípio ("Pedido criado").

Erro: fundo danger-solid, texto branco, com o que houve e a correção.

Acessibilidade: role="status" e aria-live="polite" para status e sucesso, role="alert" para erro. Com prefers-reduced-motion, sem animação.

## Números e datas

Um formatador só, sempre pt-BR. Moeda "R$ 1.234,56". Inteiro "4.870". Porcentagem "12,4%". Data "17/12/26 14:32", relativa quando é de hoje ("há 3 min"). Sem dado: travessão "—". Sinal de menos tipográfico (−).

## Tom de voz

Alinhado ao produto: direto, objetivo e impessoal. A interface descreve o estado do sistema e a ação disponível, sem falar com a pessoa.

Regras:

- Sem "você", "seu", "sua" e sem primeira pessoa ("nós", "vamos").
- Botão no infinitivo, com o objeto: "Criar pedido", "Salvar cliente", "Entrar".
- Sucesso no particípio: "Pedido criado", "Produto atualizado".
- Erro diz o que houve e como corrigir, em uma frase: "Valor deve ser maior que zero."
- Carregamento no gerúndio: "Criando…", "Atualizando…".
- Sem exclamação, sem emoji, sem gíria e sem adjetivo de efeito ("incrível", "fácil").
- Termos fixos: pedido, cliente, produto, valor, status. Os três status sempre com a mesma grafia: Pendente, Processando, Finalizado.

Exemplos:

| lugar | texto |
|---|---|
| título da lista | Pedidos |
| subtítulo | Pedidos criados, com o status atualizado em tempo real. |
| vazio | Nenhum pedido ainda. Pedidos novos aparecem aqui assim que são criados. Botão "Criar pedido". |
| busca sem resultado | Nenhum pedido encontrado para "maria". |
| login com erro ou bloqueado | E-mail ou senha incorretos. Após 5 tentativas erradas, o acesso fica bloqueado por 15 minutos. (o mesmo texto nos dois casos: a resposta não diz se o e-mail existe) |
| sessão expirada | Sessão expirada. Entrar novamente para continuar. |
| campo obrigatório | Campo obrigatório. |
| e-mail inválido | E-mail inválido. Use o formato nome@dominio.com. |
| senha fora do tamanho | Senha deve ter de 8 a 128 caracteres. |
| erro de rede | Sem conexão com o servidor. Conferir a conexão e tentar novamente. |
| tempo real caiu | Atualização em tempo real pausada. Consultando a cada 3 segundos. |
| recurso inexistente | Pedido não encontrado. |
| IA sem resposta | Pergunta fora do escopo dos pedidos. Exemplos: pedidos de hoje, valor finalizado no mês. |

## Variáveis CSS

```css
:root {
  --shell: #0B0F1C; --shell-2: #161B2B;
  --panel: #F5F7FB; --card: #FFFFFF; --sunken: #EEF1F7; --tray: #E8ECF4;
  --line: #DDE2EC; --line-strong: #8A93A6;
  --ink: #0D1220; --muted: #5B6478; --on-accent: #FFFFFF;
  --accent: #1F51FF; --accent-solid: #1F51FF; --accent-hover: #1846F3;
  --accent-strong: #1846F3; --accent-soft: #E8EFFF;
  --success: #12A150; --success-strong: #0E7A3D; --success-soft: #E6F6EC;
  --warning: #B07800; --warning-strong: #8A5A00; --warning-soft: #FFF4DB;
  --danger: #C42A1E; --danger-solid: #C0271B; --danger-soft: #FDECEA;
  --info: #0891B2; --info-strong: #0B6E82; --info-soft: #E3F6FA;
  --shadow-pop: 0 8px 24px rgba(11, 15, 28, .18);
  --focus-ring: 0 0 0 3px color-mix(in srgb, var(--accent) 30%, transparent);
}
[data-theme="dark"] {
  --panel: #0E1220; --card: #151A2A; --sunken: #1D2335; --tray: #0A0D18;
  --line: #262D42; --line-strong: #5E6888;
  --ink: #EEF1F8; --muted: #9BA3B8;
  --accent: #4F78FF; --accent-strong: #8DAAFF; --accent-soft: #16224F;
  --success: #22C55E; --success-strong: #4ADE80; --success-soft: #0F2A1B;
  --warning: #F5B400; --warning-strong: #F5C451; --warning-soft: #2E2410;
  --danger: #FF7A6B; --danger-soft: #3A1512;
  --info: #22B8D6; --info-strong: #5CD3EA; --info-soft: #0E2830;
  --shadow-pop: 0 8px 24px rgba(0, 0, 0, .5);
}
```

O tema segue o sistema operacional na primeira visita e fica salvo depois da troca manual.

O foco visível é um contorno sólido de 2px em `--accent`, definido em `base.css`: o `--focus-ring` translúcido sozinho fica abaixo de 3:1. As medidas sem cor (ícone, avatar, menu aberto e fechado, topbar, barra inferior, largura do conteúdo e do formulário, texto de campo no celular) também são tokens, em `tokens.css`.
