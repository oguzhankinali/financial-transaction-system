import { defineConfig } from 'eslint/config'
import reactHooks from 'eslint-plugin-react-hooks'
import tseslint from 'typescript-eslint'

function restrictImports(files, group, message) {
  return {
    files,
    rules: { 'no-restricted-imports': ['error', { patterns: [{ group, message }] }] },
  }
}

export default defineConfig(
  { ignores: ['dist/', 'src/shared/api/schema.ts'] },
  tseslint.configs.recommended,
  reactHooks.configs.flat.recommended,
  {
    files: ['src/**/*.{ts,tsx}'],
    rules: { 'max-lines': ['error', { max: 150, skipBlankLines: true, skipComments: true }] },
  },
  restrictImports(
    ['src/app/**'],
    ['@/features/*/**', '**/features/**', '!@/features/*'],
    'Import a feature only through its index (@/features/<name>).',
  ),
  restrictImports(
    ['src/features/**'],
    ['@/features/**', '@/app/**', '../../**'],
    'A feature may import only its own files and @/shared.',
  ),
  restrictImports(
    ['src/shared/**'],
    ['@/features/**', '@/app/**', '**/features/**', '**/app/**'],
    'shared must not depend on app or features.',
  ),
)
