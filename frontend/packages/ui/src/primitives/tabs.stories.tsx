import type { Meta, StoryObj } from '@storybook/react-vite';
import { Tabs } from './tabs';

const items = [
  { value: 'description', label: 'الوصف', content: 'وصف المنتج كما كتبه الأدمن.' },
  { value: 'specs', label: 'المواصفات', content: 'الخامة: قطن · المقاس: 40 · الضمان: سنة.' },
  { value: 'shipping', label: 'الشحن والاسترجاع', content: 'التوصيل 2–4 أيام، والاسترجاع خلال 14 يومًا.' },
  { value: 'reviews', label: 'المراجعات', content: 'خارج نطاق v1.', disabled: true }
];

const meta: Meta<typeof Tabs> = { title: 'Primitives/Tabs', component: Tabs, args: { items } };

export default meta;
type Story = StoryObj<typeof Tabs>;

export const Default: Story = {};
export const SecondTab: Story = { args: { defaultValue: 'specs' } };
