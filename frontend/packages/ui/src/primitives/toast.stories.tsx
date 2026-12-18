import type { Meta, StoryObj } from '@storybook/react-vite';
import { useState } from 'react';
import { Button } from './button';
import { Toast } from './toast';

const meta: Meta<typeof Toast> = { title: 'Primitives/Toast', component: Toast };

export default meta;
type Story = StoryObj<typeof Toast>;

function ToastExample({ tone }: { tone: 'neutral' | 'success' | 'danger' }) {
  const [open, setOpen] = useState(true);

  return (
    <>
      <Button onClick={() => setOpen(true)}>أظهر التنبيه</Button>
      <Toast
        open={open}
        onOpenChange={setOpen}
        tone={tone}
        title={tone === 'danger' ? 'فشل الحفظ' : tone === 'success' ? 'تم الحفظ' : 'تحديث'}
        description="المنتج «شامبو أرغان» تم تحديثه."
      />
    </>
  );
}

export const Neutral: Story = { render: () => <ToastExample tone="neutral" /> };
export const Success: Story = { render: () => <ToastExample tone="success" /> };
export const Danger: Story = { render: () => <ToastExample tone="danger" /> };
