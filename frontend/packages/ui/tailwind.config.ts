import type { Config } from 'tailwindcss';
import preset from './src/tokens/tailwind-preset';

/** Only used to build the Storybook stylesheet; the apps consume the preset from tokens/. */
const config: Config = {
  content: ['./src/**/*.{ts,tsx}'],
  presets: [preset as Config],
  darkMode: ['class', '[data-theme="dark"]']
};

export default config;
