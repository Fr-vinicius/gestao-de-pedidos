// Gate do projeto. Roda todos os passos em ordem e NÃO para no primeiro erro,
// para que uma execução mostre tudo o que está quebrado de uma vez.
import { spawnSync } from 'node:child_process';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '..');

const STEPS = [
  { name: 'back:build', command: 'npm run back:build' },
  { name: 'arch:check', command: 'npm run arch:check' },
  { name: 'back:test (unidade)', command: 'npm run back:test' },
  // Integração e golden usam Testcontainers: precisam do Docker ligado.
  { name: 'back:test:integration', command: 'npm run back:test:integration' },
  { name: 'front:lint', command: 'npm run front:lint' },
  { name: 'front:typecheck', command: 'npm run front:typecheck' },
  { name: 'front:test', command: 'npm run front:test' },
  { name: 'front:build', command: 'npm run front:build' },
];

const results = [];
for (const step of STEPS) {
  console.log(`\n=== ${step.name} ===`);
  const startedAt = Date.now();
  const outcome = spawnSync(step.command, { cwd: ROOT, stdio: 'inherit', shell: true });
  results.push({
    name: step.name,
    passed: outcome.status === 0,
    seconds: (Date.now() - startedAt) / 1000,
  });
}

console.log('\n=== Resumo do gate ===');
for (const result of results) {
  const mark = result.passed ? 'passou' : 'FALHOU';
  console.log(`${mark.padEnd(7)} ${result.name.padEnd(26)} ${result.seconds.toFixed(1)}s`);
}

const failed = results.filter((result) => !result.passed);
if (failed.length > 0) {
  console.log(`\nGate vermelho: ${failed.map((result) => result.name).join(', ')}.`);
  process.exit(1);
}
console.log('\nGate verde.');
