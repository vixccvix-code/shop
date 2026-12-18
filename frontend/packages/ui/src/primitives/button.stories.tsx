import type { Meta, StoryObj } from '@storybook/react-vite';
import { Button } from './button';

const meta: Meta<typeof Button> = {
  title: 'Primitives/Button',
  component: Button,
  args: { children: 'أضف للسلة' }
};

export default meta;
type Story = StoryObj<typeof Button>;

export const Primary: Story = {};
export const Secondary: Story = { args: { variant: 'secondary' } };
export const Outline: Story = { args: { variant: 'outline' } };
export const Ghost: Story = { args: { variant: 'ghost' } };
export const Danger: Story = { args: { variant: 'danger', children: 'احذف' } };
export const Link: Story = { args: { variant: 'link', children: 'مشاهدة الكل' } };
export const Sizes: Story = { render: () => (
  <div className="flex items-center gap-2">
    <Button size="sm">صغير</Button>
    <Button size="md">متوسط</Button>
    <Button size="lg">كبير</Button>
    <Button size="icon" aria-label="إضافة">+</Button>
  </div>
) };
export const Loading: Story = { args: { loading: true, children: 'جارٍ الحفظ' } };
export const Disabled: Story = { args: { disabled: true } };
