import type { Meta, StoryObj } from '@storybook/react-vite';
import { Skeleton } from './skeleton';

const meta: Meta<typeof Skeleton> = {
  title: 'Primitives/Skeleton',
  component: Skeleton,
  // padded gives the story a full-width container, which a percentage-width skeleton needs
  parameters: { layout: 'padded' }
};

export default meta;
type Story = StoryObj<typeof Skeleton>;

export const Line: Story = { render: () => <Skeleton className="h-4 w-24" /> };

export const CardShape: Story = {
  render: () => (
    <div className="flex max-w-sm flex-col gap-2">
      <Skeleton className="h-24 w-full" />
      <Skeleton className="h-4 w-full" />
      <Skeleton className="h-4 w-1/2" />
    </div>
  )
};
