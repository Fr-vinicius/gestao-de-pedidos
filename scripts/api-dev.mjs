// Sobe a API fora do compose, em http://localhost:5080, para o Vite usar pelo proxy de /api.
// As variáveis saem do .env e são montadas como o docker-compose.yml monta. Só o endereço muda:
// daqui o Postgres e o RabbitMQ são os do compose vistos pelas portas publicadas, então eles precisam estar de pé.
import { spawn } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseEnv } from 'node:util';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const ENV_FILE = join(ROOT, '.env');
const REQUIRED = [
  'POSTGRES_DB',
  'POSTGRES_APP_PASSWORD',
  'POSTGRES_OUTBOX_PASSWORD',
  'RABBITMQ_USER',
  'RABBITMQ_PASSWORD',
  'JWT_SIGNING_KEY',
  'JWT_ISSUER',
  'JWT_AUDIENCE',
];

if (!existsSync(ENV_FILE)) {
  console.error('Arquivo .env não encontrado. Copie .env.example para .env.');
  process.exit(1);
}

const env = parseEnv(readFileSync(ENV_FILE, 'utf8'));
const missing = REQUIRED.filter((name) => !env[name]);
if (missing.length > 0) {
  console.error(`Variáveis ausentes no .env: ${missing.join(', ')}.`);
  process.exit(1);
}

const api = spawn('dotnet run --project src/Pedidos.Api --launch-profile http', {
  cwd: join(ROOT, 'backend'),
  stdio: 'inherit',
  shell: true,
  env: {
    ...process.env,
    ConnectionStrings__App: `Host=localhost;Port=5432;Database=${env.POSTGRES_DB};Username=pedidos_app;Password=${env.POSTGRES_APP_PASSWORD};GSS Encryption Mode=Disable`,
    ConnectionStrings__Outbox: `Host=localhost;Port=5432;Database=${env.POSTGRES_DB};Username=pedidos_outbox;Password=${env.POSTGRES_OUTBOX_PASSWORD};GSS Encryption Mode=Disable`,
    RabbitMQ__Host: 'localhost',
    RabbitMQ__Port: '5672',
    RabbitMQ__Usuario: env.RABBITMQ_USER,
    RabbitMQ__Senha: env.RABBITMQ_PASSWORD,
    Jwt__SigningKey: env.JWT_SIGNING_KEY,
    Jwt__Issuer: env.JWT_ISSUER,
    Jwt__Audience: env.JWT_AUDIENCE,
    ANTHROPIC_API_KEY: env.ANTHROPIC_API_KEY ?? '',
    IA__Modelo: env.IA_MODELO || 'claude-haiku-5-5',
  },
});

api.on('exit', (code) => process.exit(code ?? 1));
