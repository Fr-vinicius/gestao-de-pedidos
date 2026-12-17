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

Pontos de quebra: 768px (sem barra inferior, menu recolhido), 1200px (menu aberto, 248px) e 1440px (mais colunas). O conteúdo ocupa a largura toda do painel, em qualquer tela: lista, cards e formulário vão até a borda dele, sem limite de largura. Tabela rola de lado dentro do próprio contêiner, a página nunca. Toda tela testada em 390px.

## Movimento

Movimento só onde ele explica uma mudança de estado, com os tokens de `tokens.css`: `--duracao-curta` (180ms), `--duracao-media` (220ms), `--duracao-destaque` (1,5s), `--curva-saida` (o ease-out, para o que entra) e `--curva-entrada` (o ease-in, para o que sai). Com `prefers-reduced-motion`, nada se move: o `base.css` zera as durações.

| o quê | movimento |
|---|---|
| Painel lateral | entra deslizando 40px da direita com fade, em 220ms com a curva de saída; sai pelo mesmo caminho em 180ms com a curva de entrada, e só depois a rota muda |
| Fundo do painel | escurece com fade junto com a entrada e clareia junto com a saída |
| Conteúdo da lista de pedidos | fade de 180ms ao abrir a tela |
| Linha do pedido recém-criado | entra num tom do acento mais forte que o accent-soft (`--destaque-de-linha`, porque a linha também está selecionada, e o accent-soft sozinho não apareceria) e se apaga até o fundo de repouso em 1,5s |
| Modal | entra subindo 8px com fade em 180ms, e o fundo escurece junto; fecha sem animação |
| Toast | entra subindo 8px em 180ms |
| Ponto de Processando | pulsa |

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

Título de página, de seção e de card fica sozinho, sem legenda embaixo: nada de frase de apoio que repete ou explica o título. Continuam o rótulo do campo, a ajuda que explica uma regra do campo ("De 8 a 128 caracteres."), a mensagem de erro, o estado vazio e os avisos de estado (tempo real pausado).

Moldura (`AppShell`): menu lateral e topbar na mesma faixa escura, com o painel de conteúdo recuado dentro dela. O `shared/ui` só desenha: a marca, a navegação, a conta, o caminho e a saída chegam por props, e quem liga a sessão à moldura é o `LayoutDoApp`.

- Menu lateral, de cima para baixo: a marca com o botão "Recolher menu" à direita; o bloco da conta (quadrado com as iniciais da conta em accent-soft, o nome da conta e, embaixo, o nome do usuário em caption muted); a navegação (Pedidos, Clientes, Produtos, Perguntas), com o item atual em accent-soft e `aria-current`; no pé, separado por uma linha, o cartão do usuário (círculo com a inicial em accent-solid, nome e e-mail com reticências), a chave de tema "Claro | Escuro" (`Segmented`, com sol e lua) e o "Sair" discreto, em muted.
- Recolhido, o menu mostra só os ícones, com o nome no `title` e para o leitor de tela: o bloco da conta vira o quadrado, o cartão vira o círculo, a chave de tema vira o botão de ícone e o "Sair" também. O botão leva `aria-expanded`. Começa aberto a partir de 1200px e recolhido abaixo disso; a escolha vale enquanto a página estiver aberta e não vai para o `localStorage`.
- Topbar: à esquerda o caminho da página em label ("Pedidos › Novo pedido"), tirado do `handle.titulo` das rotas; à direita o lugar da ação principal, que a página preenche com `AcaoDaPagina` (um botão primário). Sem ação, o lugar fica vazio.
- Painel de conteúdo: fundo panel, raio de 16px, borda de 1px line (no escuro, panel e shell têm tons próximos) e a moldura aparecendo em volta, 8px à direita e embaixo. Só o painel rola; o menu e a topbar ficam parados.
- Celular: sem menu lateral. A topbar mostra o caminho, a ação e o botão "Conta" (círculo com a inicial, 44px, `aria-expanded`), que abre o painel da conta logo abaixo dela: diálogo modal com o bloco da conta, o cartão do usuário, a chave de tema e "Sair", foco preso dentro, Esc, "Fechar" e clique fora fecham, e o foco volta ao botão. A navegação fica na barra inferior com os quatro itens, e o painel de conteúdo encosta nela, com 8px de cada lado.

Login e cadastro: formulário centralizado até 400px, com o título do card ("Entrar", "Criar conta") sem legenda, senha com botão de mostrar, erro embaixo do campo. No cadastro, a senha tem de 8 a 128 caracteres; no login, só é obrigatória, como no backend, para a tela não contar a regra.

Pedidos: cabeçalho só com o título, e o botão "Novo pedido" na topbar (`AcaoDaPagina`). Linha de cards com a contagem por status (Total, Pendentes, Processando, Finalizados), cada um filtrando a lista ao clicar (clicar no card marcado volta ao Total). Busca (500 ms parada antes de ir para a URL, a mesma espera dos seletores, em `ESPERA_DA_BUSCA_MS`) e filtro de status. Tabela com número do pedido, cliente, produto, valor à direita, selo de status e data relativa ("há 2 min"). Ordena pelas colunas que a API aceita (cliente, produto, valor e data; pedido e status não ordenam), cabeçalho fixo, densidade confortável de 48px, linha inteira clicável e, pelo teclado, o link do número. Filtros, busca, ordem e página ficam na URL, só com o que difere do padrão (20 por página, mais recentes primeiro). Vazio sem filtro: "Nenhum pedido ainda." com "Criar pedido"; com filtro: "Nenhum pedido encontrado para "maria"." ou "Nenhum pedido com o status Pendente.", com "Limpar filtros". Com o tempo real fora, o aviso "Atualização em tempo real pausada. Consultando a cada 3 segundos." fica no topo da lista. No celular a lista continua tabela, como o enunciado pede (tabela responsiva): mostra pedido, cliente, valor e status, esconde produto e data, e rola de lado dentro do próprio contêiner se precisar. O número do pedido exibido (`#A1B2C3`) são os 6 últimos caracteres hexadecimais do id, em maiúsculas, calculados no frontend por uma função única. Não é campo da API.

Detalhe do pedido: painel lateral de 480px por cima da lista, sem perder filtros, na rota `/pedidos/:id` (o link funciona sozinho e o voltar do navegador fecha). Topo com número e selo, dados do pedido (cliente, produto, valor, criado em), e a linha do tempo do histórico de status com data e hora com segundos de cada transição. Esc, "Fechar" e o clique fora fecham, e o foco volta ao número do pedido na lista. As setas para cima e para baixo (e os dois botões do topo) trocam para o pedido anterior ou o seguinte da página. No celular ocupa a tela inteira. Pedido inexistente ou de outra conta mostra o texto da API ("Pedido não encontrado."), sem "Tentar novamente".

Novo pedido: página própria em /pedidos/novo, com o caminho "Pedidos › Novo pedido" na topbar, no formato de formulário em seções do protótipo.

- Cabeçalho do card com "Novo pedido" à esquerda e "* obrigatório" à direita.
- O card ocupa a largura toda do painel de conteúdo.
- Cada seção é uma linha dividida por borda fina. À esquerda, numa coluna de 240px (`--form-section-side`), só o título da seção com um ponto verde quando ela está completa. À direita, os campos, no resto da largura; a partir de 1200px, os campos de uma seção ficam lado a lado (cada um com pelo menos 280px, `--form-field-min`).
- Rótulo sempre visível acima do campo, asterisco em danger no obrigatório, texto de ajuda embaixo em caption muted, erro embaixo do campo em danger.
- Rodapé no fim do card com "1 de 2 seções completas" à esquerda, e "Cancelar" e "Criar pedido" à direita.

Seções:

| seção | campos |
|---|---|
| Cliente | Cliente * (select com busca). O texto digitado é o valor do campo; a lista aparece enquanto se digita, só como ajuda. Ela mostra todos os clientes que casam com o texto, os de nome igual primeiro (inclusive os de mesmo nome, pela consulta com `nome`, porque a lista com `busca` é cortada em 20), cada um com uma segunda linha para diferenciar ("maria@exemplo.com · Cadastrado em 10/12/26 13:00", ou "Sem e-mail · ..."). Sem nenhum cliente parecido, a lista diz "Cliente novo. Cadastro feito ao criar o pedido." |
| Produto e valor | Produto * (select com busca, mostra o preço ao lado do nome, que também diferencia produtos de mesmo nome), com o mesmo comportamento ("Produto novo. Cadastro feito ao criar o pedido."). Valor * em R$, editável. Escolher um produto na lista preenche o valor com o preço, com a ajuda "Preço de cadastro: R$ 249,90." O texto digitado não preenche o valor, mesmo igual ao nome de um produto da lista. |

Comportamento:

- Cada seletor guarda **ou** o id do cadastro escolhido na lista **ou** o texto digitado, nunca os dois. No modelo, é uma união discriminada (`{ tipo: 'existente', id, nome } | { tipo: 'texto', nome }`), e o mapper envia `cliente_id` ou `cliente` (e `produto_id` ou `produto`) conforme o tipo. Digitar depois de escolher volta a ser texto.
- Não há opção "Cadastrar" na lista: o cadastro novo é feito pelo backend. Com o texto, a API procura o cadastro pelo nome na conta: nenhum, cadastra; um, usa esse; mais de um, responde 422 de nome ambíguo, e o seletor reabre com os candidatos da resposta e o erro "Mais de um cliente com esse nome. Selecionar o cliente na lista."
- Com texto preenchido a seção conta como completa e o campo não mostra "Campo obrigatório."; vazio, continua obrigatório.
- As buscas dos seletores esperam 500 ms sem tecla antes de ir à API (`ESPERA_DA_BUSCA_MS`).
- A Idempotency-Key é gerada quando a página abre e é reaproveitada em qualquer reenvio, então dois cliques ou uma nova tentativa depois de erro de rede não criam pedido duplicado.
- "Criar pedido" fica desativado até as seções obrigatórias estarem completas, e durante o envio mostra "Criando…" com spinner.
- Erro de validação da API (ProblemDetails) cai no campo certo pelo nome. Erro geral aparece em um alerta no topo do card, e não só no toast.
- Sucesso volta para a lista (com os filtros de onde se veio), mostra o toast "Pedido criado" e abre o pedido novo no painel lateral, onde dá para acompanhar o status mudando. A troca é suave (ver "Movimento"): a lista entra com fade, o painel desliza da direita e a linha do pedido novo entra destacada e se apaga.
- Sair com dados escolhidos pede confirmação dentro da página ("Sair sem criar o pedido?", "Os dados preenchidos serão descartados.", "Continuar editando" e "Descartar pedido"), pelo Cancelar, pelo menu e pelo voltar do navegador. Fechar a aba ou recarregar não pergunta: o único jeito seria o diálogo do navegador.
- No celular as duas colunas viram uma: título da seção em cima, campos embaixo, rodapé fixo na base da tela.

Clientes e produtos (`/clientes`, `/produtos`): as mesmas peças da lista de pedidos, sem cards nem filtro de status. Cabeçalho só com o título, e "Novo cliente" ou "Novo produto" na topbar (`AcaoDaPagina`). Busca por nome ("Buscar cliente por nome"), com a mesma espera de 500 ms, e a página na URL, só com o que difere do padrão (20 por página). A ordem é a da API: por nome, sem diferenciar maiúsculas. Contagem ("4 clientes") em cima da tabela e a paginação embaixo (`ListaPaginada`, a mesma da lista de pedidos).

- Tabela de clientes: nome, e-mail ("—" sem e-mail), data de cadastro (relativa quando é de hoje) e as ações. Tabela de produtos: nome, preço à direita e data de cadastro. No celular a data de cadastro se esconde e a tabela rola de lado dentro do contêiner se precisar. Nome e e-mail longos cortam com reticências, com o texto inteiro no `title`.
- Cada linha termina com Editar e Excluir (`AcoesDaLinha`): botões de ícone (lápis e lixeira) com o nome do cadastro no nome acessível ("Editar Maria Souza"); a lixeira fica vermelha só no hover e no foco. Homônimos são linhas separadas, e o e-mail (ou o preço) e a data os diferenciam. A linha não abre nada ao clicar: não há detalhe de cadastro.
- Vazio sem busca: "Nenhum cliente ainda." com "Cadastrar cliente"; com busca: "Nenhum cliente encontrado para "maria"." com "Limpar filtros". Excluído o último item da última página, a lista volta para a página que ainda tem item.

Modal de cliente e de produto (`Modal`): o formulário em seções, com uma seção só (Identificação, sem legenda), porque os dois têm poucos campos. Título "Novo cliente" ou "Editar cliente". Cliente: Nome * (até 120 caracteres) e E-mail (opcional; em branco é cliente sem e-mail). Produto: Nome * e Preço * em R$ (`MoneyField`). Rodapé com "1 de 1 seção completa", "Cancelar" e "Salvar cliente" ou "Salvar produto".

- O foco começa no Nome; Esc, "Fechar" e o clique fora fecham, e o foco volta ao botão que abriu. No celular o modal ocupa a tela inteira, com o rodapé na base.
- "Salvar" fica desativado até a seção estar completa, e durante o envio mostra "Salvando…" com spinner; enquanto envia, nada fecha o modal.
- O cadastro usa a Idempotency-Key gerada quando o modal abre, reaproveitada em qualquer reenvio. A alteração é o PUT com o cadastro inteiro.
- Erro de validação da API cai no campo pelo nome; outro erro (rede, idempotência, cadastro que sumiu) aparece num alerta no topo do modal.
- Sucesso fecha o modal, mostra o toast ("Cliente criado", "Cliente alterado") e a linha do cadastro salvo entra destacada e se apaga, como o pedido recém-criado. Salvar um cadastro invalida também as buscas dos seletores do novo pedido.
- Fechar com dados alterados pede confirmação dentro da página: "Sair sem salvar o cliente?", "Os dados preenchidos serão descartados.", "Continuar editando" e "Descartar alterações".
- O nome pode repetir o de outro cadastro: a tela não impede nem avisa, como o backend.

Excluir pede confirmação dentro da página (`ConfirmDialog`): "Excluir cliente Maria Souza?", "A exclusão não pode ser desfeita.", "Cancelar" e "Excluir cliente" em danger, com "Excluindo…" durante o envio. Excluído, o diálogo fecha, o toast diz "Cliente excluído" e a lista se atualiza. Cadastro que tem pedido não é excluído: o texto da API ("Cliente com pedidos não pode ser excluído.") aparece dentro do diálogo, que continua aberto. Cadastro que já não existe fecha o diálogo, atualiza a lista e mostra o toast de erro "Cliente não encontrado." com "A lista foi atualizada.". Pedido não tem edição nem exclusão.

Perguntas (`/perguntas`): cabeçalho só com o título e, abaixo, cards empilhados que vão até a borda do painel.

- Card da pergunta: campo "Pergunta" (até 300 caracteres, com a ajuda "Até 300 caracteres.") e o botão "Enviar pergunta" ao lado a partir de 768px, embaixo no celular; Enter envia. Embaixo, separados por uma linha, os "Exemplos": as quatro perguntas do enunciado como botões de borda fina (44px no celular), que preenchem o campo e enviam na hora.
- Enviando: o botão mostra "Consultando…" com spinner, o botão e os exemplos ficam desativados, e no lugar da resposta aparece o esqueleto do card.
- Resposta: card "Resposta" com o texto em 16px e os números (R$, quantidades, tempos, porcentagens, datas) em accent-strong e negrito. Embaixo, recolhido, "Consultas usadas (n)": cada consulta com o nome ("Contagem de pedidos"), os argumentos numa linha ("periodo: hoje · status: Pendente") e o resultado em JSON, em bloco sunken que rola de lado dentro dele.
- Erro: alerta danger com o texto da API (com o tempo de espera no 429), e a pergunta pode ser enviada de novo.
- Desligado (503 com `perguntas.desativado`): painel em warning-soft no topo, com o ícone e o texto da API ("Módulo de perguntas desativado. Configurar a chave do provedor no .env."), e o campo, o botão e os exemplos desativados. A tela só sabe que o módulo está desligado depois da primeira pergunta.

Estados obrigatórios em toda tela: primeira carga com esqueleto no formato do conteúdo; atualizando com o conteúdo antigo a 55% e "Atualizando…"; vazio com título, uma frase e a ação; erro dizendo o que houve e o que fazer, só no bloco que falhou. Abaixo de 300ms não aparece carregamento.

Ação destrutiva pede confirmação dentro da página, nunca com o confirm() do navegador.

## Toast

Canto inferior direito, acima da barra inferior no celular. Entra subindo 8px em 180ms (`--duracao-curta`). Some em 5 segundos, pausa com o mouse ou o foco em cima, no máximo 3 empilhados, o mais novo embaixo. Cada um tem o botão de ícone "Fechar aviso".

Mudança de status: fundo shell, texto branco, ponto na cor do status. Primeira linha "Pedido #A1B2C3 · Processando", segunda linha com o cliente e o produto em texto secundário. Clicar abre o detalhe do pedido.

Sucesso de ação: fundo shell, texto no particípio ("Pedido criado").

Erro: fundo danger-solid, texto branco, com o que houve e a correção.

Acessibilidade: role="status" e aria-live="polite" para status e sucesso, role="alert" para erro. Com prefers-reduced-motion, sem animação.

## Números e datas

Um formatador só, sempre pt-BR. Moeda "R$ 1.234,56". Inteiro "4.870". Porcentagem "12,4%". Data "17/12/26 14:32", relativa quando é de hoje ("agora", "há 3 min", "há 2 h"). No histórico de status, com segundos ("17/12/26 14:32:05"), porque as transições acontecem com segundos de diferença. Sem dado: travessão "—". Sinal de menos tipográfico (−).

## Tom de voz

Alinhado ao produto: direto, objetivo e impessoal. A interface descreve o estado do sistema e a ação disponível, sem falar com a pessoa.

Regras:

- Sem "você", "seu", "sua" e sem primeira pessoa ("nós", "vamos").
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
  --destaque-de-linha: color-mix(in srgb, var(--accent) 24%, var(--card));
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

O foco visível é um contorno sólido de 2px em `--accent`, definido em `base.css`: o `--focus-ring` translúcido sozinho fica abaixo de 3:1. As medidas sem cor (ícone, ponto de status, avatar, menu aberto e fechado, topbar, barra inferior, largura do formulário de acesso, coluna do título e largura mínima de campo do formulário em seções, painel lateral, largura do modal, linha da tabela, altura máxima da lista do seletor, texto de campo no celular) e as de movimento (durações e curvas) também são tokens, em `tokens.css`.
