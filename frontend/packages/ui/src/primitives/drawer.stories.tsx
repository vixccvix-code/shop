import type { Meta, StoryObj } from '@storybook/react-vite';
import { useState } from 'react';
import { Button } from './button';
import { Drawer } from './drawer';

const meta: Meta<typeof Drawer> = { title: 'Primitives/Drawer', component: Drawer };

export default meta;
type Story = StoryObj<typeof Drawer>;

function DrawerExample({ side }: { side: 'start' | 'end' }) {
  const [open, setOpen] = useState(true);

  return (
    <>
      <Button onClick={() => setOpen(true)}>افتح الدرج</Button>
      <Drawer
        open={open}
        onOpenChange={setOpen}
        title="سجل حركة المخزون"
        side={side}
        footer={<Button onClick={() => setOpen(false)}>إغلاق</Button>}
      >
        <ul className="flex flex-col gap-2 text-base">
          <li>+20 · استيراد · اليوم 09:12</li>
          <li>-2 · طلب ORD-2026-000123 · أمس 18:40</li>
          <li>+5 · تعديل يدوي · أمس 11:02</li>
        </ul>
      </Drawer>
    </>
  );
}

export const FromEnd: Story = { render: () => <DrawerExample side="end" /> };
export const FromStart: Story = { render: () => <DrawerExample side="start" /> };
