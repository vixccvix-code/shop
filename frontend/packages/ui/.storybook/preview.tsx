import type { Preview } from '@storybook/react-vite';
import '../src/styles/generated.css';

const preview: Preview = {
  parameters: {
    layout: 'centered',
    backgrounds: { default: 'page', values: [{ name: 'page', value: 'var(--bg-page)' }] }
  },
  decorators: [
    (Story) => (
      <div dir="rtl" lang="ar" className="bg-page p-6 font-arabic text-content-primary">
        <Story />
      </div>
    )
  ]
};

export default preview;
