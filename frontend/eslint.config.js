import js from '@eslint/js';
import boundaries from 'eslint-plugin-boundaries';
import reactHooks from 'eslint-plugin-react-hooks';
import reactRefresh from 'eslint-plugin-react-refresh';
import { defineConfig, globalIgnores } from 'eslint/config';
import globals from 'globals';
import tseslint from 'typescript-eslint';

const daMesmaFuncionalidade = (camadas) => ({
  element: { type: camadas, captured: { feature: '{{ from.element.captured.feature }}' } },
});

const shared = { element: { type: 'shared' } };
// O cliente HTTP e os tipos gerados do OpenAPI só aparecem nas pastas api/.
const sharedSemApi = { element: { type: 'shared', captured: { pasta: '!(api)' } } };
const sharedModel = { element: { type: 'shared', captured: { pasta: 'model' } } };
const indexDaFuncionalidade = { element: { type: 'feature', fileInternalPath: 'index.ts' } };

// O index.ts da própria funcionalidade fica de fora: importá-lo de dentro dela cria ciclo.
const indexDeOutraFuncionalidade = {
  element: {
    type: 'feature',
    fileInternalPath: 'index.ts',
    captured: { feature: '!({{ from.element.captured.feature }})' },
  },
};

const bibliotecasDeReact = [
  'react',
  'react-dom',
  'react-router',
  'react-hook-form',
  'lucide-react',
  '@tanstack/react-query',
  '@hookform/resolvers',
  '@testing-library/react',
];

export default defineConfig([
  globalIgnores(['dist', 'playwright-report', 'test-results', 'src/shared/api/schema.d.ts']),
  {
    files: ['**/*.{js,ts,tsx}'],
    extends: [js.configs.recommended, tseslint.configs.recommended],
    languageOptions: { ecmaVersion: 2022, globals: globals.node },
  },
  {
    files: ['src/**/*.{ts,tsx}'],
    extends: [reactHooks.configs.flat.recommended, reactRefresh.configs.vite],
    languageOptions: { globals: globals.browser },
  },
  {
    // Roda no navegador antes do bundle (index.html).
    files: ['public/**/*.js'],
    languageOptions: { globals: globals.browser },
  },
  {
    // Só o cliente HTTP do shared/api fala com a rede: as telas passam por hook e api/.
    files: ['src/**/*.{ts,tsx}'],
    ignores: ['src/shared/api/**'],
    rules: {
      'no-restricted-globals': [
        'error',
        { name: 'fetch', message: 'Use o cliente de shared/api/http.ts, pela camada api/.' },
      ],
      'no-restricted-properties': [
        'error',
        { object: 'window', property: 'fetch', message: 'Use o cliente de shared/api/http.ts.' },
        {
          object: 'globalThis',
          property: 'fetch',
          message: 'Use o cliente de shared/api/http.ts.',
        },
      ],
    },
  },
  {
    files: ['src/**/*.{ts,tsx}'],
    plugins: { boundaries },
    settings: {
      'import/resolver': { typescript: { project: './tsconfig.app.json' } },
      'boundaries/include': ['src/**/*'],
      'boundaries/elements': [
        { type: 'app', pattern: 'src/app', partialMatch: false },
        {
          type: 'shared',
          pattern: 'src/shared/*',
          partialMatch: false,
          capture: ['pasta'],
        },
        {
          type: 'api',
          pattern: 'src/features/*/api',
          partialMatch: false,
          capture: ['feature'],
        },
        {
          type: 'model',
          pattern: 'src/features/*/model',
          partialMatch: false,
          capture: ['feature'],
        },
        {
          type: 'hooks',
          pattern: 'src/features/*/hooks',
          partialMatch: false,
          capture: ['feature'],
        },
        {
          type: 'components',
          pattern: 'src/features/*/components',
          partialMatch: false,
          capture: ['feature'],
        },
        {
          type: 'feature',
          pattern: 'src/features/*',
          partialMatch: false,
          capture: ['feature'],
        },
      ],
    },
    rules: {
      'boundaries/no-unknown-files': 'error',
      'boundaries/no-unknown-dependencies': 'error',
      'boundaries/dependencies': [
        'error',
        {
          default: 'disallow',
          checkAllOrigins: true,
          policies: [
            { allow: { to: { module: { origin: ['external', 'core'] } } } },
            {
              from: { element: { type: 'app' } },
              allow: [{ to: sharedSemApi }, { to: indexDaFuncionalidade }],
            },
            {
              from: { element: { type: 'shared', captured: { pasta: '!(model)' } } },
              allow: { to: shared },
            },
            {
              from: indexDaFuncionalidade,
              allow: { to: daMesmaFuncionalidade(['model', 'hooks', 'components']) },
            },
            {
              from: { element: { type: 'api' } },
              allow: [{ to: daMesmaFuncionalidade('model') }, { to: shared }],
            },
            {
              from: { element: { type: 'model' } },
              allow: { to: sharedModel },
            },
            {
              from: { element: { type: 'hooks' } },
              allow: [
                { to: daMesmaFuncionalidade(['api', 'model']) },
                { to: sharedSemApi },
                { to: indexDeOutraFuncionalidade },
              ],
            },
            {
              from: { element: { type: 'components' } },
              allow: [
                { to: daMesmaFuncionalidade(['hooks', 'model']) },
                { to: sharedSemApi },
                { to: indexDeOutraFuncionalidade },
              ],
            },
            {
              from: [{ element: { type: 'model' } }, sharedModel],
              disallow: { to: { module: { source: bibliotecasDeReact } } },
              message:
                'A camada model guarda tipos e regras puras: não importa React nem bibliotecas de React ({{ dependency.source }}).',
            },
          ],
        },
      ],
    },
  },
]);
