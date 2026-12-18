import tseslint from 'typescript-eslint';
import shopUi from './eslint/index.js';

export default tseslint.config(
  { ignores: ['dist/**', 'node_modules/**'] },
  ...tseslint.configs.recommended,
  {
    files: ['**/*.ts', '**/*.tsx', '**/*.js'],
    plugins: { '@shop': shopUi },
    rules: {
      '@shop/no-raw-color': 'error'
    }
  }
);
