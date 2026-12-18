import type { Meta, StoryObj } from '@storybook/react-vite';
import { Input } from './input';

const meta: Meta<typeof Input> = {
  title: 'Primitives/Input',
  component: Input,
  args: { placeholder: 'اسم المنتج' }
};

export default meta;
type Story = StoryObj<typeof Input>;

export const Default: Story = {};
export const Filled: Story = { args: { defaultValue: 'شامبو أرغان' } };
export const Invalid: Story = { args: { invalid: true, defaultValue: '', placeholder: 'السعر مطلوب' } };
export const Disabled: Story = { args: { disabled: true, defaultValue: 'غير قابل للتعديل' } };
