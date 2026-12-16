// Retrato do diff para a skill regression-gate. Só lê o git; não altera nada.
import { execFileSync } from 'node:child_process';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '..');

function git(args, { allowFailure = false } = {}) {
  try {
    return execFileSync('git', args, { cwd: ROOT, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  } catch (error) {
    if (allowFailure) return null;
    throw error;
  }
}

const head = git(['log', '-1', '--format=%h%x09%cs%x09%s'], { allowFailure: true });
if (!head) {
  console.error('Sem repositório ou sem commit. A regressão precisa de um commit de base.');
  process.exit(2);
}

const FRONTS = [
  { name: 'back', test: (file) => /^(src|tests)\//.test(file) || /^(Pedidos\.sln|Directory\.Build\.props|global\.json)$/.test(file) },
  { name: 'front', test: (file) => file.startsWith('frontend/') },
  { name: 'infra', test: (file) => file.startsWith('infra/') || /^(docker-compose\.yml|azure-pipelines\.yml|\.dockerignore|\.env\.example)$/.test(file) },
  { name: 'docs', test: (file) => file.startsWith('docs/') || file === 'README.md' },
  { name: '.claude', test: (file) => file.startsWith('.claude/') || file === 'CLAUDE.md' },
];
const frontOf = (file) => FRONTS.find((front) => front.test(file))?.name ?? 'raiz';

const CONFIG_FILE = /(^|\/)(package\.json|tsconfig[^/]*\.json|eslint\.config\.js|vite\.config\.ts|vitest\.config\.ts|playwright\.config\.ts|Directory\.Build\.props|global\.json|\.editorconfig|\.gitignore|\.gitattributes|[^/]+\.csproj|Pedidos\.sln|docker-compose\.yml|Dockerfile)$/;
const MIGRATION = /^src\/Pedidos\.Infrastructure\/Persistencia\/Migrations\//;
const TEST_FILE = /^tests\/|\.test\.tsx?$|^frontend\/e2e\/|\.verified\.[a-z]+$/;
const ENV_FILE = /(^|\/)\.env(\.[^/]*)?$/;
const LOCKFILE = /(^|\/)package-lock\.json$/;

console.log('Base do diff (HEAD):');
console.log(`  ${head.trim()}\n`);

const status = git(['status', '--porcelain', '--untracked-files=all'])
  .split('\n')
  .filter(Boolean)
  .map((line) => {
    const code = line.slice(0, 2);
    const rest = line.slice(3);
    const renamed = rest.includes(' -> ');
    const [from, to] = renamed ? rest.split(' -> ') : [rest, rest];
    const unquote = (value) => value.replace(/^"|"$/g, '');
    return { code, file: unquote(to), previous: unquote(from) };
  });

if (status.length === 0) {
  console.log('Árvore de trabalho limpa: nada a auditar.');
  process.exit(0);
}

function numstat(extra = []) {
  const map = new Map();
  const output = git(['diff', 'HEAD', '--numstat', ...extra]);
  for (const line of output.split('\n').filter(Boolean)) {
    const [added, removed, file] = line.split('\t');
    map.set(file, { added, removed });
  }
  return map;
}
const stats = numstat();
const statsIgnoringSpace = numstat(['-w']);

console.log('Mudanças por frente:');
const byFront = new Map();
for (const entry of status) {
  const front = frontOf(entry.file);
  if (!byFront.has(front)) byFront.set(front, []);
  byFront.get(front).push(entry);
}
for (const [front, entries] of byFront) {
  console.log(`\n  [${front}]`);
  for (const entry of entries) {
    const stat = stats.get(entry.file);
    const counts = stat ? `+${stat.added} -${stat.removed}` : 'novo';
    console.log(`    ${entry.code} ${entry.file}  (${counts})`);
  }
}

const notes = [];
const deleted = (entry) => entry.code.includes('D');
for (const entry of status) {
  const { file } = entry;
  if (TEST_FILE.test(file) && !entry.code.includes('?') && !entry.code.includes('A')) {
    notes.push(`Teste ${deleted(entry) ? 'APAGADO' : 'alterado'}: ${file}. Confira que nenhuma asserção foi afrouxada.`);
  }
  if (MIGRATION.test(file) && !entry.code.includes('?') && !entry.code.includes('A')) {
    notes.push(`Migration existente ${deleted(entry) ? 'apagada' : 'alterada'}: ${file}. Migration em commit não se edita.`);
  }
  if (ENV_FILE.test(file) && !file.endsWith('.env.example')) {
    notes.push(`Arquivo de ambiente no diff: ${file}. Não pode ser versionado.`);
  }
  if (CONFIG_FILE.test(file)) {
    notes.push(`Configuração alterada: ${file}. Confirme que a tarefa pedia isso.`);
  }
  const full = stats.get(file);
  const ignoringSpace = statsIgnoringSpace.get(file);
  if (full && !ignoringSpace) {
    notes.push(`Só espaço em branco mudou: ${file}. Reverta se não foi pedido.`);
  }
  if (LOCKFILE.test(file)) {
    const manifest = file.replace('package-lock.json', 'package.json');
    if (!status.some((other) => other.file === manifest)) {
      notes.push(`Lockfile mudou sem o manifesto: ${file}.`);
    }
  }
  if (file === 'docs/API.md') {
    notes.push('O contrato mudou (docs/API.md): back e front precisam de teste para o que mudou.');
  }
}
const codeFronts = [...byFront.keys()].filter((front) => front === 'back' || front === 'front');
if (codeFronts.length > 1) {
  notes.push('Back e front no mesmo diff: commits separados, um por frente.');
}

console.log('\nPontos de atenção:');
if (notes.length === 0) console.log('  nenhum.');
for (const note of [...new Set(notes)]) console.log(`  - ${note}`);

console.log('\nÚltimo commit que mexeu em cada arquivo alterado:');
const byCommit = new Map();
for (const entry of status) {
  const last = entry.code.includes('?')
    ? null
    : git(['log', '-1', '--format=%h%x09%cs%x09%s', '--', entry.previous], { allowFailure: true });
  const key = last && last.trim() ? last.trim() : 'sem histórico, leia inteiro';
  if (!byCommit.has(key)) byCommit.set(key, []);
  byCommit.get(key).push(entry.file);
}
for (const [commit, files] of byCommit) {
  console.log(`\n  ${commit}`);
  for (const file of files) console.log(`    ${file}`);
}
console.log('\nA comparação de regressão é com o último commit de CADA arquivo, não com o HEAD.');
