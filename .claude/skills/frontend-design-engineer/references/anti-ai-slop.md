# Interface genérica e texto de assistente

Tela com cara de gerada é defeito. O sinal não é um elemento só: é o acúmulo de escolhas padrão. Este
é um painel operacional de pedidos, denso e sóbrio. Passe por esta lista em toda tela nova e em toda
auditoria.

## Sinais visuais, e o que fazer aqui

| sinal | neste produto |
|---|---|
| Gradiente roxo ou azul em card, fundo com mancha de cor | Sem gradiente. Fundo `--panel`, card `--card` com borda de 1px `--line` |
| Azul do acento em tudo | O acento (`--accent`) é holofote: ação principal, foco, linha selecionada, status Processando. Um botão primário por tela |
| Sombra e raio grande em toda superfície | Borda no lugar de sombra. Sombra só no que flutua (menu, modal, painel lateral, toast). Raios da escala: 4, 8, 12, 16 |
| Três cards com ícone em quadrado arredondado, título e duas linhas cinza | Cards de contagem mostram número e rótulo, e filtram a lista ao clicar. Nada decorativo |
| Tudo centralizado numa coluna estreita | Conteúdo alinhado à esquerda, ocupando a largura toda do painel, com a tabela e o formulário de borda a borda |
| Emoji como ícone | Ícones do lucide-react, 16 ou 20px, com a cor do texto ao lado |
| Espaço uniforme sem ritmo | Escala 4 a 40. Mais espaço entre grupos do que dentro do grupo |
| Dado de exemplo arrumado demais | Teste com nome longo, valor de 7 dígitos, lista vazia e lista de 100 linhas |
| Animação por enfeite | Só o que explica uma mudança de estado: o toast (sobe 8px), o painel lateral (desliza da direita e volta), o fundo dele, o fade da lista, o destaque da linha recém-criada e o ponto pulsando de Processando. Durações e curvas dos tokens. Tudo parado com `prefers-reduced-motion` |
| Cor como única pista | O status sempre aparece escrito, com o selo e o ponto |
| Número em fonte proporcional | Números tabulares em tudo que é número, valor alinhado à direita |
| `confirm()` e `alert()` do navegador | Confirmação dentro da página, com o `ConfirmDialog` |

## Sinais de texto

| sinal | no lugar |
|---|---|
| Fala com a pessoa: "Você ainda não tem pedidos", "Seus pedidos" | "Nenhum pedido ainda." "Pedidos" |
| Legenda embaixo do título que repete ou explica o título | Título sozinho, na página, na seção e no card |
| Primeira pessoa do sistema: "Não conseguimos carregar", "Vamos criar" | "Não foi possível carregar os pedidos. Tentar novamente." |
| Interjeição e entusiasmo: "Pronto!", "Tudo certo!", "Ops!" | "Pedido criado" |
| Adjetivo de efeito: "rápido", "fácil", "incrível" | Sem adjetivo |
| Vazio educado: "Parece que não há nada por aqui ainda" | "Nenhum pedido ainda. Pedidos novos aparecem aqui assim que são criados." |
| Botão sem objeto: "Enviar", "Confirmar", "OK" | "Criar pedido", "Salvar cliente", "Entrar" |
| Erro sem saída: "Algo deu errado" | O que houve e como corrigir, em uma frase: "Valor deve ser maior que zero." |
| Travessão no meio da frase, dois-pontos antes de explicar | Duas frases curtas |
| Reticências de três pontos em carregamento | Gerúndio com o caractere de reticências: "Criando…" |
| Variação de termo: "ordem", "compra", "solicitação" | Sempre "pedido". Status sempre `Pendente`, `Processando`, `Finalizado` |
| Formato de número improvisado | Um formatador só: "R$ 1.234,56", "17/12/26 14:32", "há 3 min", "—" quando não há dado |

## Antes de entregar

Leia a tela inteira como quem a usa pela primeira vez e não conhece o projeto. Se um texto poderia
estar em qualquer produto, ou uma escolha visual existe só porque é o padrão, troque.
