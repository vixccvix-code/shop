import type { Meta, StoryObj } from '@storybook/react-vite';
import { Select } from './select';

const options = [
  { value: 'newest', label: 'الأحدث' },
  { value: 'price_asc', label: 'الأقل سعرًا' },
  { value: 'price_desc', label: 'الأعلى سعرًا' },
  { value: 'discount', label: 'الأعلى خصمًا', disabled: true }
];

const meta: Meta<typeof Select> = {
  title: 'Primitives/Select',
  component: Select,
  args: { label: 'الترتيب', options }
};

export default meta;
type Story = StoryObj<typeof Select>;

export const Default: Story = {};
export const Selected: Story = { args: { defaultValue: 'price_asc' } };
export const Invalid: Story = { args: { invalid: true, label: 'القسم (مطلوب)' } };
export const Disabled: Story = { args: { disabled: true } };
