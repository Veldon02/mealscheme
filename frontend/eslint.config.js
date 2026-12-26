import { readdirSync } from 'node:fs';
import { join } from 'node:path';
import js from '@eslint/js';
import vitest from '@vitest/eslint-plugin';
import { defineConfig, globalIgnores } from 'eslint/config';
import { createTypeScriptImportResolver } from 'eslint-import-resolver-typescript';
import { importX } from 'eslint-plugin-import-x';
import reactHooks from 'eslint-plugin-react-hooks';
import testingLibrary from 'eslint-plugin-testing-library';
import tseslint from 'typescript-eslint';

const root = import.meta.dirname;
const testFiles = ['src/**/*.test.{ts,tsx}'];

const foldersIn = (path) =>
  readdirSync(join(root, path), { withFileTypes: true })
    .filter((entry) => entry.isDirectory())
    .map((entry) => entry.name);

const features = foldersIn('src/features');
const sharedFolders = foldersIn('src').filter((name) => !['app', 'features', 'testing'].includes(name));

// Imports go one way: shared folders -> features -> app. The lists come from the folders, so new ones are covered.
const oneWayImports = [
  {
    target: sharedFolders.map((name) => `./src/${name}`),
    from: ['./src/features', './src/app'],
    message: 'Shared folders must not import from features/ or app/.',
  },
  {
    target: './src/features',
    from: './src/app',
    message: 'Features must not import from app/.',
  },
  ...features.map((name) => ({
    target: `./src/features/${name}`,
    from: './src/features',
    except: [`./${name}`],
    message: 'A feature must not import another feature. Combine them in a route in app/routes/.',
  })),
];

const onlyTestsImportTesting = {
  target: './src',
  from: './src/testing',
  message: 'Only tests may import from testing/.',
};

const restrictPaths = (zones) => ({
  'import-x/no-restricted-paths': ['error', { basePath: root, zones }],
});

export default defineConfig(
  globalIgnores(['dist/', 'src/api/generated/']),
  js.configs.recommended,
  tseslint.configs.recommended,
  {
    files: ['src/**/*.{ts,tsx}'],
    extends: [reactHooks.configs.flat.recommended],
    plugins: { 'import-x': importX },
    settings: {
      // Without a resolver for TypeScript files and the @/ alias, no-restricted-paths reports nothing.
      'import-x/resolver-next': [createTypeScriptImportResolver({ project: join(root, 'tsconfig.json') })],
    },
    rules: restrictPaths([...oneWayImports, onlyTestsImportTesting]),
  },
  {
    files: [...testFiles, 'src/testing/**'],
    rules: restrictPaths(oneWayImports),
  },
  {
    files: testFiles,
    extends: [vitest.configs.recommended, testingLibrary.configs['flat/react']],
    rules: {
      'vitest/consistent-test-it': ['error', { fn: 'it' }],
      // A describe block is named after a component or function, which keeps its own casing.
      'vitest/prefer-lowercase-title': ['error', { ignore: ['describe'] }],
      'vitest/valid-title': [
        'error',
        { mustNotMatch: { it: ['\\bshould\\b', 'Say what happens, without "should".'] } },
      ],
    },
  },
);
