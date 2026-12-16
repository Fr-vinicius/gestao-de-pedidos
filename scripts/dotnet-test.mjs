// Roda `dotnet test` em cada projeto recebido e continua mesmo se um falhar.
// Projeto que ainda não tem nenhum arquivo de teste é pulado e listado no resumo,
// para o gate não ficar vermelho por uma fase que ainda não começou nem verde por engano.
import { spawnSync } from 'node:child_process';
import { readdirSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

// Os comandos rodam de dentro de backend/, para o global.json e o manifesto de ferramentas valerem.
const BACKEND = resolve(dirname(fileURLToPath(import.meta.url)), '..', 'backend');
const projects = process.argv.slice(2);

if (projects.length === 0) {
  console.error('Uso: node scripts/dotnet-test.mjs <projeto> [<projeto>...]');
  process.exit(2);
}

function hasTestFiles(directory) {
  for (const entry of readdirSync(directory, { withFileTypes: true })) {
    if (entry.name === 'bin' || entry.name === 'obj') continue;
    const fullPath = join(directory, entry.name);
    if (entry.isDirectory() && hasTestFiles(fullPath)) return true;
    if (entry.isFile() && /Tests?\.cs$/.test(entry.name)) return true;
  }
  return false;
}

let failed = false;
const skipped = [];
for (const project of projects) {
  if (!hasTestFiles(join(BACKEND, project))) {
    skipped.push(project);
    continue;
  }
  const outcome = spawnSync(`dotnet test ${project} --nologo`, {
    cwd: BACKEND,
    stdio: 'inherit',
    shell: true,
  });
  if (outcome.status !== 0) failed = true;
}

for (const project of skipped) {
  console.log(`Sem testes ainda: ${project} (nenhum arquivo *Tests.cs).`);
}
process.exit(failed ? 1 : 0);
