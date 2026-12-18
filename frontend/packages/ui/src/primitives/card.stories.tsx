import type { Meta, StoryObj } from '@storybook/react-vite';
import { Card, CardBody, CardHeader, CardTitle } from './card';
import { Badge } from './badge';

const meta: Meta<typeof Card> = { title: 'Primitives/Card', component: Card };

export default meta;
type Story = StoryObj<typeof Card>;

export const Default: Story = {
  render: () => (
    <Card className="w-full max-w-sm">
      <CardHeader>
        <CardTitle>طلبات اليوم</CardTitle>
        <Badge variant="brand">98</Badge>
      </CardHeader>
      <CardBody>جديد: 34 · مقارنة بالأمس +12%</CardBody>
    </Card>
  )
};
