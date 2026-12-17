import { defineConfig, devices } from '@playwright/test';

// O endereço do compose. E2E_BASE_URL aponta a suíte para outro lugar (o Vite, por exemplo).
const baseURL = process.env.E2E_BASE_URL ?? 'http://localhost:8080';

export default defineConfig({
  testDir: './e2e',
  // Um teste por vez: as contas que a suíte cria contam no limite de cadastro da API, que é por IP
  // (3 por minuto), e em paralelo os testes disputariam as mesmas vagas.
  workers: 1,
  fullyParallel: false,
  forbidOnly: Boolean(process.env.CI),
  retries: 0,
  // Cabe a espera do Retry-After quando a suíte roda de novo dentro do mesmo minuto (até 60 s).
  timeout: 120_000,
  expect: { timeout: 10_000 },
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL,
    locale: 'pt-BR',
    timezoneId: 'America/Sao_Paulo',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [
    {
      name: 'desktop',
      testMatch: 'jornada.spec.ts',
      use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 900 } },
    },
    {
      name: 'celular',
      testMatch: 'celular.spec.ts',
      use: {
        ...devices['Desktop Chrome'],
        viewport: { width: 390, height: 844 },
        isMobile: true,
        hasTouch: true,
      },
    },
  ],
});
