# Design system do projeto

Tokens, medidas, tipografia, controles, casca, camadas, telas, toast, números e tom de voz. A fonte de verdade dos valores é o código (`frontend/src/shared/styles/tokens.css`). Se este arquivo e o código divergirem, corrija os dois no mesmo trabalho.

Regras fixas: só tokens, nunca valor literal de cor, raio, espaço ou camada. Borda no lugar de sombra em repouso. O status sempre aparece escrito. Toda tela nos dois temas e em 390px. O visual é sóbrio: neutros cinza sem tom de azul, acento só onde há ação, números grandes leves, nada decorativo.

## Cor

A casca (menu lateral e, no celular, a barra do alto e a barra inferior) é cinza-escuro neutro nos dois temas. O acento azul (#053BCE) só aparece em ação (botão primário), foco, seleção (linha, card, chip marcados) e no ícone do item ativo do menu.

### Tokens por tema

| token | claro | escuro | uso |
|---|---|---|---|
| shell | #1c1b1f | #1c1b1f | fundo da casca |
| shell-2 | #28272c | #28272c | item ativo e hover do menu |
| panel | #f9f9f9 | #1b1a1e | fundo do conteúdo |
| card | #ffffff | #232227 | cards, modais, campos, tabela |
| sunken | #f1f1f1 | #2c2b31 | bandeja da chave segmentada, esqueleto, selo neutro |
| line | #eaeaea | #38373e | bordas de card e divisórias |
| line-strong | #cfcfd4 | #4a4950 | borda de campo, de botão outline e de chip |
| ink | #1a1a1a | #f0f0f2 | texto principal |
| muted | #62686b | #9696a0 | rótulos, cabeçalho de tabela, texto secundário, placeholder |
| accent | #053bce | #8aa6ff | foco, borda de campo focado, borda de seleção |
| accent-solid | #053bce | #053bce | fundo do botão primário, logo, avatar (texto branco) |
| accent-hover | #0431ad | #0431ad | hover do botão primário |
| accent-strong | #053bce | #8aa6ff | azul como texto: links, número do pedido, item marcado |
| accent-soft | #e3eafb | #0c1a40 | linha selecionada, card e chip marcados, anel de foco |
| success / success-strong | #067a42 | #3fdd78 | texto do selo Finalizado |
| success-soft | #e6f9ef | #0d2a1b | fundo do selo Finalizado |
| warning / warning-strong | #8a5a00 | #f5c451 | texto do selo Pendente, alerta de atenção |
| warning-soft | #fef3c7 | #3a2c06 | fundo do selo Pendente |
| info / info-strong | #0b4a8a | #8cc4ff | texto do selo Processando |
| info-soft | #dceeff | #0f2440 | fundo do selo Processando |
| danger | #c2410c | #ff8a5c | erro como texto, ícone e borda |
| danger-solid | #c2410c | #c2410c | botão de excluir e toast de erro (texto branco) |
| danger-soft | #fff0ea | #3a1609 | fundo de alerta de erro |
| row-hover | #eeeef2 | #323138 | hover de linha, de opção e de botão de ícone |
| row-alt | #f6f6f8 | #1f1e23 | linha par da tabela |

Tokens da casca, iguais nos dois temas: `shell-ink` (#ffffff, texto forte e item ativo), `shell-text` (branco a 72%, item do menu), `shell-icon` (branco a 50%, ícone do menu), `shell-icon-active` (#6f8fff, ícone do item ativo), `shell-line` (branco a 8%, divisória do pé do menu), `shell-sunken` (#141417, bandeja da chave de tema). Dentro do menu e do painel da conta, o CSS da casca redefine `--ink`, `--muted`, `--line`, `--card`, `--sunken` e `--row-hover` com esses valores: os componentes de `shared/ui` usados ali seguem a casca sem variante própria.

O tema claro também vale em `[data-theme="light"]`, além de `:root`: assim uma peça pode usar o tema oposto ao da página (o toast faz isso).

### Contraste conferido

| par | claro | escuro |
|---|---|---|
| ink sobre card | 17,4 | 13,9 |
| muted sobre card / row-alt / sunken | 5,7 / 5,2 / 5,0 | 5,4 / 5,7 / 4,8 |
| branco sobre accent-solid | 8,3 | 8,3 |
| accent-strong sobre card | 8,3 | 6,8 |
| branco sobre danger-solid | 5,2 | 5,2 |
| success sobre success-soft | 5,0 | 8,7 |
| warning sobre warning-soft | 5,3 | 8,4 |
| info sobre info-soft | 7,5 | 8,5 |
| danger sobre danger-soft | 4,7 | 7,0 |
| shell-text / shell-icon sobre shell | 9,3 / 5,2 | 9,3 / 5,2 |
| shell-icon-active sobre shell-2 | 5,0 | 5,0 |

Limite que fica: a borda de campo (line-strong sobre o card, 1,6 no claro e 1,8 no escuro) fica abaixo de 3:1, por decisão do dono (o desenho aprovado). O foco compensa: borda em accent com o anel de 3px.

## Status do pedido

| status | selo |
|---|---|
| Pendente | warning-soft com warning-strong |
| Processando | info-soft com info-strong |
| Finalizado | success-soft com success-strong |

Selo suave (`Badge`): 22px de altura, raio 6, 12px 500, sem borda. O status sempre aparece escrito. A cor sozinha não basta.

## Medidas

Espaço: 4, 8, 12, 16, 20, 24, 32 e 40px (`--space-1` a `--space-10`).

Raio: 4px (`--radius-sm`) no esqueleto e na seta de ordenar; 6px (`--radius-badge`) em selo e opção de lista; 8px (`--radius-md`) em botão, campo, chip, lista flutuante, alerta e toast; 12px (`--radius-lg`) em card, tabela e KPI; 16px (`--radius-xl`) em modal, confirmação e no canto do painel de conteúdo; 20px (`--radius-2xl`) no painel do assistente; redondo (`--radius-full`) só no que é redondo (avatar, ponto, botão do assistente).

Sombra: `--shadow-card` (0 1px 2px a 6%) só na opção marcada da chave segmentada; `--shadow-pop` (0 8px 24px a 12%; 40% no escuro) no que flutua (lista do seletor, modal, painel lateral, toast); `--shadow-fab` e `--shadow-chat` no botão e no painel do assistente. Card em repouso tem borda de 1px e nenhuma sombra.

Alturas de controle: 32px (`--control-sm`) em campo, select, busca, chip e botão pequeno; 36px (`--control-md`) no botão padrão; 44px (`--control-lg`) de alvo de toque no celular, onde o campo tem 44px e texto de 16px. Linha de tabela 48px (`--table-row`), cabeçalho 40px (`--table-head`). Menu 232px aberto (`--menu-open`) e 64px recolhido (`--menu-closed`). Painel lateral 480px (`--detail-panel`), modal 440px (`--modal`).

Ícones: lucide-react, traço 2, 16px em botões, campos, listas e botões de ícone; 18px com traço 1,7 no menu; 16px dentro do logo de 28px.

Pontos de quebra: 768px (sai a barra inferior, entra o menu lateral, recolhido até 1199px se ninguém escolheu) e 1200px (menu aberto, conteúdo com 32px de lado). O conteúdo ocupa a largura toda do painel, sem limite de largura. Tabela rola de lado dentro do próprio contêiner, a página nunca.

## Camadas

A ordem de empilhamento é de tokens (`--camada-*`), nunca número solto:

| token | valor | o quê |
|---|---|---|
| camada-fixa | 1 | cabeçalho fixo da tabela |
| camada-flutuante | 10 | lista do seletor |
| camada-painel | 20 | painel lateral de detalhe e painel da conta no celular |
| camada-modal | 30 | modal de formulário |
| camada-confirmacao | 40 | confirmação, inclusive por cima de um modal |
| camada-assistente | 50 | botão e painel do assistente flutuante |
| camada-toast | 60 | avisos, por cima de tudo |

Posição do assistente: `--assistente-botao` (56px), `--assistente-lado` (16px no celular, 24px a partir de 768px), `--assistente-base` (acima da barra inferior no celular; 24px a partir de 768px), `--assistente-largura` (400px) e `--assistente-altura` (min(600px, 80vh)). O toast se posiciona a partir desses tokens, acima do botão, e o conteúdo da página reserva o espaço do botão embaixo, para ele não cobrir o fim da lista. O teste `shared/styles/camadas.test.ts` confere a ordem e o uso dos tokens.

## Movimento

Movimento só onde ele explica uma mudança de estado, com os tokens de `tokens.css`: `--duracao-curta` (180ms), `--duracao-media` (220ms), `--duracao-destaque` (1,5s), `--curva-saida` (o ease-out, para o que entra) e `--curva-entrada` (o ease-in, para o que sai). Com `prefers-reduced-motion`, nada se move: o `base.css` zera as durações.

| o quê | movimento |
|---|---|
| Painel lateral | entra deslizando 40px da direita com fade, em 220ms com a curva de saída; sai pelo mesmo caminho em 180ms com a curva de entrada, e só depois a rota muda |
| Fundo do painel, do modal e da confirmação | véu `--veu` (shell a 40%), escurece com fade na entrada |
| Linha do pedido recém-criado | entra em `--destaque-de-linha` e se apaga até o fundo de repouso em 1,5s |
| Modal | entra subindo 8px com fade em 180ms; fecha sem animação |
| Toast | entra subindo 8px em 180ms |
| Hover de botão, campo, linha e item do menu | cor em 180ms |

## Tipografia

Inter auto-hospedada (`@fontsource/inter`, licença OFL, só o subconjunto latino nos pesos 300, 400, 500 e 600, importada no `main.tsx`; sem CDN, a CSP do Nginx só aceita a própria origem), com fallback de sistema. Números tabulares em tudo que é número.

| estilo | tamanho, peso, entrelinha | uso |
|---|---|---|
| num-lg | 28 · 300 · 36 | número do KPI |
| title-page | 20 · 600 · 28 | título da página, o maior texto da tela |
| title-panel | 18 · 600 · 26 | título do painel lateral |
| title-section | 16 · 600 · 24 | título de modal, de card de formulário, nome da marca |
| title-card | 15 · 600 · 22 | título de card e de estado vazio |
| body | 14 · 400 · 20 | texto, células, campo, opção de lista |
| label | 13 · 500 · 18 | rótulo de botão, item de menu, nome de métrica, toast |
| caption | 12 · 400/500 · 16 | rótulo de campo (500, muted), cabeçalho de tabela, selo, contagem, paginação |

## Controles

- `Button`: `variante` primary (accent-solid, texto branco, hover accent-hover), outline (card com borda line-strong), ghost e danger (danger-solid); `tamanho` md (36px, padrão) ou sm (32px); 13px 500, raio 8, ícone de 16px; desativado a 50%; `carregando` troca o ícone pelo spinner e mantém a cor.
- `IconButton`: 32px (sm) ou 36px (md), ícone de 16px em muted, hover em row-hover; 44px no celular.
- Campos (`TextField`, `MoneyField`, `Select`, `Combobox`, `SearchInput`): o visual único está em `shared/styles/campo.module.css`, e cada um o compõe (`composes`). 32px, borda line-strong, hover em muted, foco com borda accent e anel de 3px em accent-soft, erro com borda danger e a mensagem embaixo em 12px. Rótulo sempre visível acima, 12px 500 muted. Sem asterisco e sem legenda de obrigatório: o obrigatório vai só no `aria-required`. O recuo interno muda pelas variáveis `--recuo-esquerdo` e `--recuo-direito`, nunca redeclarando o padding.
- `Combobox`: lista flutuante (card, borda line, raio 8, `--shadow-pop`, 4px de recuo), cada opção com o nome em 14px e a segunda linha (`detalhe`) em 12px muted; `lateral` mostra um valor à direita do nome. Opção ativa em row-hover, escolhida em accent-soft.
- `SearchInput`: lupa à esquerda, botão "Limpar busca" à direita quando há texto.
- `Segmented`: `variante` bandeja (padrão: faixa sunken, opção marcada em card com `--shadow-card`; a chave de tema) ou chips (peças de 32px com borda line-strong; marcada com borda accent, fundo accent-soft e texto accent-strong; a barra de filtros de uma lista).
- `Badge`: selo suave por tom (success, warning, info, accent, danger, neutral), com ponto opcional.
- `Table`: contêiner card com borda line e raio 12; cabeçalho de 40px em 12px 500 muted, fixo; linhas de 48px, pares em row-alt, hover da linha inteira em row-hover, selecionada em accent-soft; célula com 16px de lado (12px no celular). Ordenação pelo próprio texto do cabeçalho (`Th` com `ordenacao`): a seta da coluna ordenada fica forte, a das outras apagada e acende no hover e no foco, com `aria-sort`.
- `KpiCard`: card com o nome em 13px 500 muted e o número em 28px 300; marcado (filtro aplicado) com borda accent e fundo accent-soft.
- `PageHeader`: título em 20px 600 à esquerda e a ação principal à direita, na mesma linha, sem legenda; 20px abaixo.
- `Modal`: 440px, raio 16, cabeçalho com o título em 16px 600 e o "Fechar", separado por uma linha; tela cheia no celular. `FormSection` é o bloco de campos (um embaixo do outro, 16px entre eles, 20px de recuo) e `FormFooter` o rodapé com as ações à direita, separado por uma linha, preso na base no celular.
- `DetailPanel`: 480px encostado à direita, da altura da tela, borda à esquerda e `--shadow-pop`; título em 18px 600; tela cheia no celular.
- `ConfirmDialog`: até 440px, raio 16, título 16px 600, o que se perde em muted, "Cancelar" outline e a confirmação em danger.
- `Alert`: raio 8, fundo do tom suave, borda do tom a 30% e o texto no tom forte.
- `EmptyState`, `ErrorState`, `Skeleton`, `Spinner`, `Pagination` (12px muted e os dois botões de ícone), `ListaPaginada` (contagem em 12px muted em cima, paginação embaixo) e `AcoesDaLinha` (lápis e lixeira, a lixeira em danger só no hover e no foco).

## Telas e componentes

Título de página, de seção e de card fica sozinho, sem legenda embaixo: nada de frase de apoio que repete ou explica o título. Continuam o rótulo do campo, a ajuda que explica uma regra do campo ("De 8 a 128 caracteres."), a mensagem de erro, o estado vazio e os avisos de estado (tempo real pausado).

Casca (`AppShell`): menu lateral escuro à esquerda e o painel de conteúdo, que ocupa todo o resto da largura e é o único que rola. O `shared/ui` só desenha: a marca, a navegação, o usuário e a saída chegam por props, e quem liga a sessão à casca é o `LayoutDoApp`.

- Menu lateral (232px), de cima para baixo: a marca (logo de 28px em accent-solid com o ícone da sacola e "Pedidos" em 16px 600 branco) com o botão "Recolher menu" à direita; a navegação (Pedidos, Clientes, Produtos), itens de 36px em 13px 500 com ícone de 18px, o atual com fundo shell-2, texto branco, ícone em shell-icon-active e `aria-current`; no pé, separado por uma linha, o cartão do usuário (círculo com a inicial em accent-solid, nome e e-mail com reticências; enquanto carrega ou se falhar, "Carregando usuário…" ou "Dados do usuário indisponíveis."), a chave de tema "Claro | Escuro" (`Segmented` em bandeja, com sol e lua) e o "Sair" com o desenho de um item do menu.
- Recolhível: o botão recolhe para só os ícones (64px) e reabre; leva `aria-expanded`. Recolhido, a marca vira o logo com o botão de expandir embaixo, o nome de cada item fica no `title` e para o leitor de tela, o cartão vira o círculo, a chave de tema vira o botão de ícone e o "Sair" também. A escolha fica guardada no `localStorage` (`menu-recolhido`, em `shared/lib/menu.ts`), como o tema; sem escolha, começa aberto a partir de 1200px e recolhido abaixo disso.
- Sem barra no topo no desktop: o título da tela aparece uma vez só, dentro da página (`PageHeader`), com a ação principal à direita na mesma linha.
- Painel de conteúdo: fundo panel, recuado 8px do topo, encostado na direita e na base, com só o canto superior esquerdo arredondado (16px) e borda line no topo e à esquerda (no escuro, panel e shell têm tons próximos). Recuo interno de 24px (32px de lado a partir de 1200px), largura inteira e espaço embaixo para o botão do assistente.
- Celular: sem menu lateral. A barra do alto mostra a marca e o botão "Conta" (círculo com a inicial, 44px, `aria-expanded`), sem o nome da tela; ele abre o painel da conta logo abaixo: diálogo modal com o cartão do usuário, a chave de tema e "Sair", foco preso dentro, Esc, "Fechar" e clique fora fecham, e o foco volta ao botão. A navegação fica na barra inferior, e o painel de conteúdo encosta nela, de lado a lado, com os cantos de cima arredondados.

Login e cadastro: formulário centralizado até 400px, com o título do card ("Entrar", "Criar conta") sem legenda, senha com botão de mostrar, erro embaixo do campo. No cadastro, a senha tem de 8 a 128 caracteres; no login, só é obrigatória, como no backend, para a tela não contar a regra.

Pedidos: `PageHeader` com o título à esquerda e o botão "Novo pedido" à direita, na mesma linha (se não couber, o botão desce para baixo do título). Linha de cards com a contagem por status (Total, Pendentes, Processando, Finalizados), cada um filtrando a lista ao clicar (clicar no card marcado volta ao Total). Busca (500 ms parada antes de ir para a URL, a mesma espera dos seletores, em `ESPERA_DA_BUSCA_MS`) e filtro de status. Tabela com número do pedido, cliente, produto, valor à direita, selo de status e data relativa ("há 2 min"). Ordena pelas colunas que a API aceita (cliente, produto, valor e data; pedido e status não ordenam), cabeçalho fixo, densidade confortável de 48px, linha inteira clicável e, pelo teclado, o link do número. Filtros, busca, ordem e página ficam na URL, só com o que difere do padrão (20 por página, mais recentes primeiro). Vazio sem filtro: "Nenhum pedido ainda." com "Criar pedido"; com filtro: "Nenhum pedido encontrado para "maria"." ou "Nenhum pedido com o status Pendente.", com "Limpar filtros". Com o tempo real fora, o aviso "Atualização em tempo real pausada. Consultando a cada 3 segundos." fica no topo da lista. No celular a lista continua tabela, como o enunciado pede (tabela responsiva): mostra pedido, cliente e status, esconde produto, valor e data (o valor aparece no detalhe), e rola de lado dentro do próprio contêiner se precisar. A partir de 768px o valor volta, e produto e data também. O número do pedido exibido (`#A1B2C3`) são os 6 últimos caracteres hexadecimais do id, em maiúsculas, calculados no frontend por uma função única. Não é campo da API.

Detalhe do pedido: painel lateral de 480px por cima da lista, sem perder filtros, na rota `/pedidos/:id` (o link funciona sozinho e o voltar do navegador fecha). Topo com número e selo, dados do pedido (cliente, produto, valor, criado em), e a linha do tempo do histórico de status com data e hora com segundos de cada transição. Esc, "Fechar" e o clique fora fecham, e o foco volta ao número do pedido na lista. As setas para cima e para baixo (e os dois botões do topo) trocam para o pedido anterior ou o seguinte da página. No celular ocupa a tela inteira. Pedido inexistente ou de outra conta mostra o texto da API ("Pedido não encontrado."), sem "Tentar novamente".

Novo pedido: página própria em /pedidos/novo.

- Cabeçalho do card só com o título "Novo pedido".
- O card ocupa a largura toda do painel de conteúdo.
- Um bloco único de campos (`FormSection`), sem título de seção, sem ponto de completo e sem contagem, um embaixo do outro.
- Rótulo sempre visível acima do campo, sem asterisco nem legenda de obrigatório (o obrigatório vai só no `aria-required`), texto de ajuda embaixo em caption muted, erro embaixo do campo em danger.
- Rodapé (`FormFooter`) no fim do card só com "Cancelar" e "Criar pedido", à direita.

Campos:

| campo | comportamento |
|---|---|
| Cliente | Select com busca. O texto digitado é o valor do campo; a lista aparece enquanto se digita, só como sugestão. Ela mostra todos os clientes que casam com o texto, os de nome igual primeiro (inclusive os de mesmo nome, pela consulta com `nome`, porque a lista com `busca` é cortada em 20), cada um com uma segunda linha para diferenciar ("maria@exemplo.com · Cadastrado em 10/12/26 13:00", ou "Sem e-mail · ..."). Sem nenhum cliente parecido, a lista não abre e não há texto de aviso. |
| Produto | Select com busca, mostra o preço ao lado do nome, que também diferencia produtos de mesmo nome, com o mesmo comportamento do cliente. |
| Valor | Em R$, editável. Escolher um produto na lista preenche o valor com o preço, sem texto de ajuda. O texto digitado não preenche o valor, mesmo igual ao nome de um produto da lista. |

Comportamento:

- Cada seletor guarda **ou** o id do cadastro escolhido na lista **ou** o texto digitado, nunca os dois. No modelo, é uma união discriminada (`{ tipo: 'existente', id, nome } | { tipo: 'texto', nome }`), e o mapper envia `cliente_id` ou `cliente` (e `produto_id` ou `produto`) conforme o tipo. Digitar depois de escolher volta a ser texto.
- Não há opção "Cadastrar" na lista nem selo de novo: o cadastro novo é feito pelo backend. Com o texto, a API sempre cadastra um cliente (e um produto) novo, mesmo que já exista outro com o mesmo nome; só a escolha na lista usa um cadastro existente.
- Com texto preenchido o campo conta como preenchido e não mostra "Campo obrigatório."; vazio, continua obrigatório.
- As buscas dos seletores esperam 500 ms sem tecla antes de ir à API (`ESPERA_DA_BUSCA_MS`).
- A Idempotency-Key é gerada quando a página abre e é reaproveitada em qualquer reenvio, então dois cliques ou uma nova tentativa depois de erro de rede não criam pedido duplicado.
- "Criar pedido" fica desativado até o formulário estar completo, e durante o envio mostra "Criando…" com spinner.
- Erro de validação da API (ProblemDetails) cai no campo certo pelo nome. Erro geral aparece em um alerta no topo do card, e não só no toast.
- Sucesso volta para a lista (com os filtros de onde se veio), mostra o toast "Pedido criado" e abre o pedido novo no painel lateral, onde dá para acompanhar o status mudando. A troca é suave (ver "Movimento"): a lista entra com fade, o painel desliza da direita e a linha do pedido novo entra destacada e se apaga.
- Sair com dados escolhidos pede confirmação dentro da página ("Sair sem criar o pedido?", "Os dados preenchidos serão descartados.", "Continuar editando" e "Descartar pedido"), pelo Cancelar, pelo menu e pelo voltar do navegador. Fechar a aba ou recarregar não pergunta: o único jeito seria o diálogo do navegador.
- No celular os campos ficam um embaixo do outro, com o rodapé fixo na base da tela.

Clientes e produtos (`/clientes`, `/produtos`): as mesmas peças da lista de pedidos, sem cards nem filtro de status. `PageHeader` com o título e, na mesma linha, "Novo cliente" ou "Novo produto". Busca por nome ("Buscar cliente por nome"), com a mesma espera de 500 ms, e a ordem e a página na URL, só com o que difere do padrão (20 por página, por nome de A a Z). Ordena pelos cabeçalhos, como a lista de pedidos: nome, e-mail (clientes) ou preço (produtos) e data de cadastro; ações não ordenam. Na URL a data é `data`, e a API recebe `criado_em`. Contagem ("4 clientes") em cima da tabela e a paginação embaixo (`ListaPaginada`, a mesma da lista de pedidos).

- Tabela de clientes: nome, e-mail ("—" sem e-mail), data de cadastro (relativa quando é de hoje) e as ações. Tabela de produtos: nome, preço à direita e data de cadastro. No celular a data de cadastro se esconde e a tabela rola de lado dentro do contêiner se precisar. Nome e e-mail longos cortam com reticências, com o texto inteiro no `title`.
- Cada linha termina com Editar e Excluir (`AcoesDaLinha`): botões de ícone (lápis e lixeira) com o nome do cadastro no nome acessível ("Editar Maria Souza"); a lixeira fica vermelha só no hover e no foco. Homônimos são linhas separadas, e o e-mail (ou o preço) e a data os diferenciam. A linha não abre nada ao clicar: não há detalhe de cadastro.
- Vazio sem busca: "Nenhum cliente ainda." com "Cadastrar cliente"; com busca: "Nenhum cliente encontrado para "maria"." com "Limpar filtros". Excluído o último item da última página, a lista volta para a página que ainda tem item.

Modal de cliente e de produto (`Modal`): um bloco único de campos (`FormSection`), sem título de seção nem contagem. Título "Novo cliente" ou "Editar cliente". Cliente: Nome (obrigatório, até 120 caracteres) e E-mail (opcional; em branco é cliente sem e-mail). Produto: Nome e Preço em R$ (`MoneyField`), os dois obrigatórios. Rodapé com "Cancelar" e "Salvar cliente" ou "Salvar produto".

- O foco começa no Nome; Esc, "Fechar" e o clique fora fecham, e o foco volta ao botão que abriu. No celular o modal ocupa a tela inteira, com o rodapé na base.
- "Salvar" fica desativado até o formulário estar completo, e durante o envio mostra "Salvando…" com spinner; enquanto envia, nada fecha o modal.
- O cadastro usa a Idempotency-Key gerada quando o modal abre, reaproveitada em qualquer reenvio. A alteração é o PUT com o cadastro inteiro.
- Erro de validação da API cai no campo pelo nome; outro erro (rede, idempotência, cadastro que sumiu) aparece num alerta no topo do modal.
- Sucesso fecha o modal, mostra o toast ("Cliente criado", "Cliente alterado") e a linha do cadastro salvo entra destacada e se apaga, como o pedido recém-criado. Salvar um cadastro invalida também as buscas dos seletores do novo pedido.
- Fechar com dados alterados pede confirmação dentro da página: "Sair sem salvar o cliente?", "Os dados preenchidos serão descartados.", "Continuar editando" e "Descartar alterações".
- O nome pode repetir o de outro cadastro: a tela não impede nem avisa, como o backend.

Excluir pede confirmação dentro da página (`ConfirmDialog`): "Excluir cliente Maria Souza?", "A exclusão não pode ser desfeita.", "Cancelar" e "Excluir cliente" em danger, com "Excluindo…" durante o envio. Excluído, o diálogo fecha, o toast diz "Cliente excluído" e a lista se atualiza. Cadastro que tem pedido não é excluído: o texto da API ("Cliente com pedidos não pode ser excluído.") aparece dentro do diálogo, que continua aberto. Cadastro que já não existe fecha o diálogo, atualiza a lista e mostra o toast de erro "Cliente não encontrado." com "A lista foi atualizada.". Pedido não tem edição nem exclusão.

Assistente (as perguntas não têm tela nem rota): botão redondo de 56px no canto inferior direito de toda tela com sessão, em accent com ícone de conversa branco e `--shadow-fab`, que cresce 5% no hover e mostra a dica "Perguntar sobre os pedidos" (pílula card acima dele) no hover e no foco. Clicar troca o botão pelo painel de conversa no mesmo canto: 400×min(600px, 80vh), raio 20, borda line, `--shadow-chat`, entrando de baixo em 220ms; abaixo de 768px, tela cheia.

- Cabeçalho: círculo accent-soft com o ícone, "Assistente" em 14px 600 e o botão de ícone "Fechar assistente". Esc também fecha, e o foco volta ao botão redondo. Ao abrir, o foco vai para o campo.
- Falas presas ao fim da área (coluna invertida: a mais nova sempre à vista), 14px, até 82% da largura, raio 16 com o canto de quem fala reto (4px): a pergunta à direita em accent-soft; a resposta à esquerda em sunken com borda line. A primeira fala é a saudação "Posso responder perguntas sobre os pedidos desta conta." e, enquanto a conversa está vazia, as quatro perguntas do enunciado aparecem embaixo como sugestões (botões de borda line-strong, 13px, 32px; 44px no celular) que enviam na hora.
- Resposta: os números (R$, quantidades, tempos, porcentagens, datas) em accent-strong e 600; embaixo, em 12px muted, a linha recolhível "Consultas: Contagem de pedidos, Soma do valor", que abre cada consulta com os argumentos numa linha e o resultado em JSON, num bloco card que rola de lado dentro do balão.
- Pensando: balão do assistente com três pontos de 6px pulando em sequência (parados com movimento reduzido); o leitor de tela ouve "Consultando os pedidos…". A região das falas é `role="log"` com `aria-live="polite"`.
- Campo: o campo do design system, uma linha que cresce até cinco, "Digitar pergunta", até 300 caracteres, com o botão quadrado accent "Enviar pergunta" ao lado (36px; 44px no celular), desativado com o campo vazio ou com uma pergunta em andamento. Enter envia, Shift+Enter quebra a linha.
- Erro (429, 503 e os outros): balão à esquerda em danger-soft com borda e texto danger, com o texto da API (e o tempo de espera no 429); a pergunta pode ser feita de novo.
- Desligado (`GET /analytics/ask/status` com `ativo: false`, consultado quando o painel abre, ou 503 com `perguntas.desativado`): aviso warning-soft abaixo da saudação com o ícone e o texto "Módulo de perguntas desativado. Configurar a chave do provedor no .env.", e o campo, o enviar e as sugestões travados.
- A conversa fica só em memória: continua ao fechar e abrir o painel e some ao recarregar ou sair.

Estados obrigatórios em toda tela: primeira carga com esqueleto no formato do conteúdo; atualizando com o conteúdo antigo a 55% e "Atualizando…"; vazio com título, uma frase e a ação; erro dizendo o que houve e o que fazer, só no bloco que falhou. Abaixo de 300ms não aparece carregamento.

Ação destrutiva pede confirmação dentro da página, nunca com o confirm() do navegador.

## Toast

Na camada mais alta (`--camada-toast`), acima do assistente, dos modais e das confirmações. Canto inferior direito, acima do botão do assistente (e da barra inferior no celular), com até 400px de largura. Entra subindo 8px em 180ms (`--duracao-curta`). Some em 5 segundos, pausa com o mouse ou o foco em cima, no máximo 3 empilhados, o mais novo embaixo. Cada um tem o botão de ícone "Fechar aviso".

Desenho: raio 8, `--shadow-pop`, 13px, no tema oposto ao da página (escuro na página clara, claro na página escura), pelo `data-theme` do próprio aviso.

Mudança de status: primeira linha "Pedido #A1B2C3 · Processando" com o ponto na cor do status (`ponto`: warning, info ou success), segunda linha com o cliente e o produto em 12px muted. Clicar abre o detalhe do pedido.

Sucesso de ação: texto no particípio ("Pedido criado").

Erro: fundo danger-solid, texto branco, com o que houve e a correção.

Acessibilidade: role="status" e aria-live="polite" para status e sucesso, role="alert" para erro. Com prefers-reduced-motion, sem animação.

## Números e datas

Um formatador só, sempre pt-BR. Moeda "R$ 1.234,56". Inteiro "4.870". Porcentagem "12,4%". Data "17/12/26 14:32", relativa quando é de hoje ("agora", "há 3 min", "há 2 h"). No histórico de status, com segundos ("17/12/26 14:32:05"), porque as transições acontecem com segundos de diferença. Sem dado: travessão "—". Sinal de menos tipográfico (−).

## Tom de voz

Alinhado ao produto: direto, objetivo e impessoal. A interface descreve o estado do sistema e a ação disponível, sem falar com a pessoa.

Regras:

- Sem "você", "seu", "sua" e sem primeira pessoa ("nós", "vamos").
- Exceção: as falas do assistente (a saudação e as respostas do modelo) podem usar primeira pessoa e tratar a pessoa por "você"; decisão do dono, 17/12/2026.
- Botão no infinitivo, com o objeto: "Criar pedido", "Salvar cliente", "Entrar".
- Sucesso no particípio: "Pedido criado", "Produto atualizado".
- Erro diz o que houve e como corrigir, em uma frase: "Valor deve ser maior que zero."
- Carregamento no gerúndio: "Criando…", "Atualizando…".
- Sem exclamação, sem emoji, sem gíria e sem adjetivo de efeito ("incrível", "fácil").
- Título de página, de seção e de card sem legenda embaixo. Se o texto só repete ou explica o título, ele sai.
- Termos fixos: pedido, cliente, produto, valor, status. Os três status sempre com a mesma grafia: Pendente, Processando, Finalizado.

Exemplos:

| lugar | texto |
|---|---|
| título da lista | Pedidos (sem legenda embaixo) |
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

Os valores estão em `frontend/src/shared/styles/tokens.css`, agrupados como as tabelas acima: cor por tema (`:root` e `[data-theme="light"]` para o claro, `[data-theme="dark"]` para o escuro), tokens da casca, espaço, raio, controles, medidas, camadas, assistente, tipografia e movimento.

O tema segue o sistema operacional na primeira visita e fica salvo depois da troca manual.

O foco visível é um contorno sólido de 2px em `--accent`, definido em `base.css`; nos campos, o foco é a borda accent com o anel `--focus-ring` (3px em accent-soft).
