import type { Meta, StoryObj } from '@storybook/react-vite';
import { Badge } from './badge';

const meta: Meta<typeof Badge> = { title: 'Primitives/Badge', component: Badge, args: { children: 'جديد' } };

export default meta;
type Story = StoryObj<typeof Badge>;

export const Neutral: Story = {};
export const Brand: Story = { args: { variant: 'brand', children: 'الأكثر مبيعًا' } };
export const Success: Story = { args: { variant: 'success', children: 'متوفر' } };
export const Warning: Story = { args: { variant: 'warning', children: 'كمية محدودة' } };
export const Danger: Story = { args: { variant: 'danger', children: 'نفد المخزون' } };
export const Discount: Story = { args: { variant: 'discount', children: 'خصم 40%' } };
