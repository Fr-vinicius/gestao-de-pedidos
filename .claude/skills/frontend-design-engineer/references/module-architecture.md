# Arquitetura de módulos do frontend

As camadas, o que cada uma pode importar, o que é global e como a regra é garantida. A lei é o `CLAUDE.md`; este arquivo é o detalhe.

## Stack

- React 19, Vite e TypeScript em modo estrito.
- React Router para as rotas, TanStack Query para cache e sincronização dos dados do servidor, React Hook Form com Zod para formulários.
- Tipos da API gerados do OpenAPI com openapi-typescript.
- Estilo com variáveis CSS (os tokens da "Cor") e CSS Modules. Sem biblioteca de componentes pronta, para o padrão de UI ser seguido à risca.
- Ícones com lucide-react.

## Arquitetura: funcionalidades com camadas leves

O frontend é organizado por funcionalidade, e cada funcionalidade corresponde a um contexto do backend: `auth`, `pedidos`, `clientes`, `produtos` e `analises`. Dentro de cada uma, as pastas separam o que muda por motivos diferentes.

| pasta | o que tem | pode importar | não pode importar |
|---|---|---|---|
| api | chamadas HTTP da funcionalidade, mappers do JSON da API para o modelo e de volta, leitura do SSE | model, shared | hooks, components |
| model | tipos do modelo (Pedido, StatusDoPedido), regras puras (rótulo e tom de cada status) e o schema de validação | shared/model | React, api, hooks, components |
| hooks | hooks do TanStack Query que chamam a api, estado de tela que não é visual | api, model, shared | components |
| components | páginas e componentes da funcionalidade. Só desenham e chamam hooks | hooks, model, shared | api |
| index.ts | API pública da funcionalidade | | |

Regras:

- Os tipos gerados do OpenAPI só aparecem em `api/`. Se a API mudar um campo, a mudança fica nos mappers e não espalha pelas telas.
- O mapper converte o JSON em snake_case para o modelo em camelCase. Data vira Date, valor vira Dinheiro, status vira o tipo StatusDoPedido.
- Componente nunca chama fetch nem `api/` direto. Sempre passa por um hook.
- Uma funcionalidade só usa outra pelo `index.ts` dela. A página de novo pedido usa o `SelectDeCliente` exportado por `clientes/index.ts`, sem importar arquivos internos de clientes.
- A Idempotency-Key nasce no hook `useCriarPedido` quando a página abre (`useState(() => gerarChaveDeIdempotencia())`) e vale para qualquer reenvio daquela página. No cadastro de cliente e de produto, nasce no `useSalvarCliente` e no `useSalvarProduto`, quando o modal abre.
- As consultas de uma funcionalidade começam pela mesma chave (`['clientes', ...]`, `['produtos', ...]`): salvar ou excluir um cadastro invalida a lista da tela e as buscas do seletor do novo pedido de uma vez.
- Não existem portas, casos de uso de repasse nem contêiner de dependências no frontend. A regra de negócio está no backend, e no frontend a complexidade fica no contrato com a API, nas regras de tela e na sessão com o tempo real, que já estão isolados nas pastas acima.

Motivo da escolha: a arquitetura acompanha onde está a complexidade. No backend, a regra de negócio justifica DDD e camadas completas. No frontend, a Clean Architecture completa criaria casos de uso que só repassam chamadas e portas com uma única implementação, o que é código a mais sem ganho e pouco idiomático em React. Sem camada nenhuma, o formato do JSON e as regras espalhariam pelos componentes. As camadas leves isolam exatamente o contrato da API e as regras, com metade dos arquivos.

## O que é global (`shared/`)

Regra: se não sabe nada do negócio, é global. Se sabe o que é pedido, cliente ou produto, fica na funcionalidade.

```
src/shared/
  ui/                         componentes do design system, sem regra de negócio
    Button/                   primary, outline, ghost, danger · tamanho md (36px) ou sm (32px) · estado carregando · 44px no celular
    IconButton/
    TextField/                rótulo, ajuda, erro, obrigatório
    MoneyField/               campo de R$ com máscara
    Select/                   dropdown simples
    Combobox/                 dropdown com busca
    Segmented/                bandeja (a chave de tema) ou chips (a barra de filtros)
    SearchInput/
    FormSection/              o bloco de campos do formulário, um embaixo do outro
    FormFooter/               as ações: Cancelar e a ação principal
    Modal/                    diálogo de formulário curto: foco preso, Esc e clique fora fecham (menos durante o envio), foco devolvido
    ConfirmDialog/            confirmação dentro da página, com o erro da ação dentro dele e o estado confirmando
    DetailPanel/
    Table/                    Table, Th (ordenação com aria-sort), Td, Linha (clicável, selecionada, destacada), densidade, linhas alternadas
    AcoesDaLinha/             Editar e Excluir no fim da linha, com o nome do item no nome acessível
    ListaPaginada/            contagem, tabela e paginação, com os estados atualizando, vazio e erro
    Pagination/
    Badge/                    tons: success, warning, accent, info, danger, neutral
    Toast/                    ProvedorDeToasts (a fila, no app) e useToast
    Alert/, EmptyState/, ErrorState/, Skeleton/, Spinner/
    PageHeader/               só o título da página, sem legenda
    KpiCard/
    AppShell/                 menu lateral recolhível (escolha guardada), painel de conteúdo em largura inteira; no celular, barra do alto com a marca, barra inferior e painel da conta
  model/
    dinheiro.ts               a máscara do campo de R$ (dígitos como centavos, texto colado)
    escolhaDeCadastro.ts      a união { tipo: 'existente', id, nome } | { tipo: 'texto', nome } e a comparação de nomes da API
    validacoes.ts             regras atômicas: obrigatorio, nome, email, dinheiroPositivo, exigirValor
    filtroDaLista.ts          busca, página e tamanho de uma lista na URL, e a página com os totais
    erroDaApi.ts              o erro de toda chamada, o texto dele, e a falha de um formulário (erro por campo e geral)
  lib/
    formatadores.ts           moeda, número, decimal, data, data com segundos, data relativa (sempre pt-BR)
    idempotencia.ts           gerar a chave de idempotência
    foco.ts                   focáveis e Tab preso dentro de diálogo
    tema.ts, menu.ts          as duas preferências guardadas no localStorage: o tema e o menu recolhido
  styles/
    tokens.css, base.css      os tokens dos dois temas, as camadas e a base global
    campo.module.css          o visual único de campo, composto (composes) pelos campos do ui/
  api/
    http.ts                   cliente base (get, post, put, delete): token em memória, refresh, ProblemDetails, Idempotency-Key, totais da lista nos headers
    sse.ts                    stream de SSE via fetch com o token: renova, reconecta com espera crescente e avisa a queda
  hooks/
    useTema.ts, useMediaQuery.ts, useAgora.ts, useCampoDeEscolha.ts
    useDebounce.ts            e ESPERA_DA_BUSCA_MS (500 ms), a espera única das buscas digitadas
    useBuscaNaUrl.ts          o texto da busca de uma lista, que vai para a URL depois da espera
    useFiltroDaLista.ts       busca e página de uma lista de cadastros guardadas na URL
    useDevolverFoco.ts        o diálogo devolve o foco a quem abriu
  testes/                     só para os testes: MSW, tela simulada, stream de SSE controlado e renderizarRotas
```

Validações: as regras atômicas ficam em `shared/model/validacoes.ts`, e cada funcionalidade monta o próprio schema com elas. Assim cada mensagem de erro existe em um lugar só e o pedido e o produto usam exatamente a mesma regra de valor.

```ts
// shared/model/validacoes.ts
export const obrigatorio = z.string().trim().min(1, MENSAGENS.obrigatorio);
export const email = obrigatorio.refine(temFormatoDeEmail, MENSAGENS.emailInvalido);
export const dinheiroPositivo = z
  .number({ error: 'Campo obrigatório.' })
  .positive('Valor deve ser maior que zero.')
  .refine((v) => Math.round(v * 100) === v * 100, 'Use no máximo duas casas decimais.');

// features/pedidos/model/validacao.ts
export const novoPedidoSchema = z.object({
  clienteId: obrigatorio,
  produtoId: obrigatorio,
  valor: dinheiroPositivo,
});

// features/produtos/model/validacao.ts
export const produtoSchema = z.object({
  nome: obrigatorio.max(120, 'Use no máximo 120 caracteres.'),
  preco: dinheiroPositivo,
});
```

Regras do global:

- O `shared/` nunca importa de uma funcionalidade. O `Badge` conhece só tons. Quem sabe que Processando é azul é o `SeloDeStatus`, dentro de pedidos, que usa o `Badge`.
- Componente com regra de negócio fica na funcionalidade, mesmo quando outra funcionalidade usa. O `SelectDeCliente` fica em `clientes/`, montado sobre o `Combobox` global, e é exportado pelo `index.ts` de clientes.
- Só vai para o global o que é peça do design system ou o que já é usado em dois lugares. Componente feito uma vez e "talvez reutilizável" fica na funcionalidade até aparecer o segundo uso.
- Todo componente global usa só os tokens (ver "Cor") e tem teste.

## Como a regra é garantida

`eslint-plugin-boundaries` no lint, com os elementos `app`, `shared`, `api`, `model`, `hooks`, `components` e as funcionalidades. Importação proibida quebra o lint e, portanto, o gate.

## Exemplo do fluxo de criação

```ts
// features/pedidos/api/pedidosApi.ts
export const pedidosApi = {
  async criar(dados: NovoPedido, chave: string): Promise<Pedido> {
    // O cliente devolve `unknown`: o formato é conferido aqui, na camada api, antes de virar modelo.
    const corpo = await http.post('/orders', paraDto(dados), { idempotencyKey: chave });
    return deDto(esquemaDoPedido.parse(corpo));
  },
  listar: async (filtro: FiltroDePedidos) => deDtoPagina(await http.get(caminhoDaLista(filtro))),
  obter: async (id: string) => deDto(esquemaDoPedido.parse(await http.get(`/orders/${id}`))),
};

// features/pedidos/hooks/useCriarPedido.ts
export function useCriarPedido() {
  const qc = useQueryClient();
  const [chave] = useState(gerarChaveDeIdempotencia);
  const mutacao = useMutation({
    mutationFn: (dados: NovoPedido) => pedidosApi.criar(dados, chave),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['pedidos'] }),
  });
  // A falha chega à tela já traduzida pela api/: erro por campo e erro geral.
  return {
    enviando: mutacao.isPending,
    enviar: (dados: NovoPedido, { aoCriar, aoFalhar }) =>
      mutacao.mutate(dados, { onSuccess: aoCriar, onError: (e) => aoFalhar(falhaAoCriar(e)) }),
  };
}

// features/pedidos/components/PaginaDeNovoPedido.tsx
const form = useForm<FormularioDoNovoPedido, unknown, NovoPedido>({
  resolver: zodResolver(novoPedidoSchema),
});
const criar = useCriarPedido();
const enviar = form.handleSubmit((dados) => criar.enviar(dados, { aoCriar, aoFalhar }));
```

Rotas: `/entrar`, `/cadastro`, `/pedidos`, `/pedidos/novo`, `/pedidos/:id` (abre a lista com o painel lateral), `/clientes`, `/produtos`. As perguntas não têm rota: o `Assistente` (exportado por `analises/index.ts`) fica no `LayoutDoApp`, em todas as telas com sessão, e guarda a conversa só em memória (some ao recarregar ou sair).

Tempo real: o `TempoRealDePedidos` (exportado por `pedidos/index.ts`) fica no `LayoutDoApp`, que só existe com sessão. Ele mantém o stream (um por aba, fechado ao sair), aplica cada aviso no cache do TanStack Query, mostra o toast e diz às telas, por contexto, se o tempo real está de pé; com ele fora, as consultas da tela se repetem a cada 3 segundos (`refetchInterval`).
