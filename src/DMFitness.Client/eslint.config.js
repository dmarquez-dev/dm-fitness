import js from '@eslint/js'
import perfectionist from 'eslint-plugin-perfectionist'
import reactHooks from 'eslint-plugin-react-hooks'
import { defineConfig, globalIgnores } from 'eslint/config'
import tseslint from 'typescript-eslint'

const internal = (dir) => `^(\\.{1,2}/)+${dir}(/|$)`

export default defineConfig([
  globalIgnores(['dist', 'coverage', 'playwright-report', 'test-results']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [js.configs.recommended, tseslint.configs.recommended, reactHooks.configs.flat.recommended],
    plugins: { perfectionist },
    rules: {
      'perfectionist/sort-imports': ['error', {
        groups: [
          'react',
          ['builtin', 'external'],
          'internal-types', { newlinesBetween: 0 },
          'internal-api', { newlinesBetween: 0 },
          'internal-auth', { newlinesBetween: 0 },
          'internal-components', { newlinesBetween: 0 },
          'internal-pages',
          ['parent', 'sibling', 'index'],
          'unknown',
        ],
        customGroups: [
          { groupName: 'react', elementNamePattern: ['^react$', '^react-dom(/|$)', '^@tanstack/react-router$'] },
          { groupName: 'internal-types', elementNamePattern: internal('types') },
          { groupName: 'internal-api', elementNamePattern: internal('api') },
          { groupName: 'internal-auth', elementNamePattern: internal('auth') },
          { groupName: 'internal-components', elementNamePattern: internal('components') },
          { groupName: 'internal-pages', elementNamePattern: internal('pages') },
        ],
      }],
    },
  },
])
