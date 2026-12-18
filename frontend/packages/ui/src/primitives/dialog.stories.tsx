import type { Meta, StoryObj } from '@storybook/react-vite';
import { useState } from 'react';
import { Button } from './button';
import { Dialog } from './dialog';

const meta: Meta<typeof Dialog> = { title: 'Primitives/Dialog', component: Dialog };

export default meta;
type Story = StoryObj<typeof Dialog>;

function DialogExample() {
  const [open, setOpen] = useState(true);

  return (
    <>
      <Button onClick={() => setOpen(true)}>افتح الحوار</Button>
      <Dialog
        open={open}
        onOpenChange={setOpen}
        title="حذف المنتج؟"
        description="لا يمكن التراجع عن هذا الإجراء."
        footer={
          <>
            <Button variant="outline" onClick={() => setOpen(false)}>إلغاء</Button>
            <Button variant="danger" onClick={() => setOpen(false)}>حذف</Button>
          </>
        }
      >
        سيُخفى المنتج من المتجر ويبقى في السجل.
      </Dialog>
    </>
  );
}

export const Default: Story = { render: () => <DialogExample /> };
