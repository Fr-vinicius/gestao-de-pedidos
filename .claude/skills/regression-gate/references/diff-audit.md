# Auditoria do diff

## Comandos

```bash
npm run changes                 # retrato por frente, pontos de atenção, último commit de cada arquivo
git diff HEAD --stat
git diff HEAD -- <arquivo>      # trecho por trecho
git diff HEAD -w -- <arquivo>   # sem espaço em branco: o que sobra é mudança de verdade
git log -1 --format=%h -- <arquivo>
git diff <hash-do-ultimo-commit-do-arquivo> -- <arquivo>
```

## Os três vereditos

- **PEDIDO**: o trecho faz o que a tarefa pediu.
- **CONSEQUÊNCIA**: não foi pedido, mas é exigido pelo que foi pedido.
- **EXCESSO**: nem pedido nem exigido. Reverte, mesmo que seja "melhoria".

### Consequências legítimas neste projeto

| mudou | o que acompanha |
|---|---|
| Rota (request, response, status HTTP) | `docs/API.md`, teste de integração, golden test da resposta, tipos do front regenerados (`npm --prefix frontend run api:types`) e o mapper em `features/<x>/api` |
| Agregado ou objeto de valor | teste de unidade em `backend/tests/Pedidos.Domain.Tests`, mapeamento do EF Core, migration se a tabela muda |
| Tabela ou coluna | migration nova, política de RLS e GRANTs na mesma migration, `docs/ARQUITETURA.md` ("Modelo de dados") |
| Tabela de negócio nova | schema do contexto (nunca `public`), `conta_id`, chave composta, query filter, RLS com `FORCE`, teste com duas contas |
| Caso de uso novo | registro no contêiner de dependências, teste em `backend/tests/Pedidos.Application.Tests` |
| Mensagem (corpo, propriedade, routing key) | `docs/API.md` ("Mensagens na fila"), teste de integração do publicador e do consumidor, versão da mensagem |
| Topologia do RabbitMQ | `docs/RABBITMQ.md` |
| Variável de ambiente | `.env.example`, `docker-compose.yml`, tabela de variáveis em `docs/ARQUITETURA.md` |
| Serviço do compose | healthcheck, `depends_on` com condição, README (endereços) |
| Componente de `shared/ui` | teste do componente, uso só de tokens |
| Texto de tela | conferência contra o tom de voz (CLAUDE.md §10) |
| Dependência nova | motivo na resposta, licença conferida (CLAUDE.md §0), lockfile junto com o manifesto |

## Padrões de excesso

| padrão | como aparece | ação |
|---|---|---|
| Reformatação | linhas que somem com `-w` | reverte o arquivo ou os trechos |
| Imports reordenados ou `using` mexido sem uso novo | diff só no topo do arquivo | reverte |
| Renomeação não pedida | símbolo trocado em vários arquivos | reverte |
| Refatoração embutida | método extraído, classe movida "aproveitando" | reverte; vira tarefa própria |
| Comentário mexido | texto de comentário alterado sem mudança de código | reverte |
| Teste afrouxado | asserção removida, valor esperado trocado, `Skip`, `.skip`, `.only` | reverte e corrige o código |
| Golden aprovado sem leitura | `.verified.*` alterado sem explicação na tarefa | reverte; relê a diferença |
| Configuração | `.csproj`, `Directory.Build.props`, `tsconfig`, `eslint.config.js`, `vite.config.ts` | só fica se a tarefa exigia |
| Lockfile sem manifesto | `package-lock.json` sozinho no diff | reverte |
| Migration editada | arquivo em `Persistencia/Migrations` que já está em commit | reverte; cria migration nova |
| Arquivo de outra fase | código de mensageria numa tarefa de domínio | reverte; pertence à fase dele (CLAUDE.md §15) |
| Resto de tentativa | arquivo solto, `Console.WriteLine`, `console.log`, código comentado | apaga |
| Erro engolido | `catch` vazio, `catch { return null; }` | reverte; erro explícito |
| Segredo | valor real em código, teste, compose ou `.env.example` | apaga e avisa |
| Documento de plano | arquivo de fase, roteiro ou plano | apaga (CLAUDE.md §0) |

## Comparação com o último commit de cada arquivo

A pergunta não é "o que mudou desde o HEAD", é "o que este arquivo entregava no último commit que
mexeu nele, e isso continua de pé?". Para cada arquivo alterado que já tem histórico:

1. `git log -1 --format='%h %s' -- <arquivo>`: o que aquele commit entregou.
2. `git show <hash> --stat`: os testes que vieram junto. Eles ainda existem e passam?
3. `git diff <hash> -- <arquivo>`: algum comportamento daquele commit foi desfeito sem ser pedido?

Exemplo: a tarefa é "adicionar filtro por status em `GET /orders`" e o diff toca
`ListarPedidosHandler.cs`, cujo último commit foi "feat(api): lista de pedidos em array com totais
nos headers". Confira que o array continua sendo o corpo e que `X-Total-Count` continua saindo, e que
o teste de integração e o golden daquele commit continuam passando sem alteração.

## Reversão

```bash
git checkout HEAD -- <arquivo>     # desfaz o arquivo inteiro (só com caminho explícito)
git apply -R <patch>               # desfaz um trecho, a partir de `git diff HEAD -- <arquivo>` editado
```

Arquivo novo que é excesso: apague o arquivo. Proibidos: `git stash`, `git reset --hard`,
`git checkout .`, `git clean`, `git restore` sem caminho.
