import * as DialogPrimitive from '@radix-ui/react-dialog';
import type { ReactNode } from 'react';
import { cn } from '../lib/cn';

export interface DrawerProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  side?: 'start' | 'end';
  children?: ReactNode;
  footer?: ReactNode;
  className?: string;
}

/** Side sheet. RTL-first: 'end' is the inline-end edge, which is the left side in Arabic. */
export function Drawer({ open, onOpenChange, title, side = 'end', children, footer, className }: DrawerProps) {
  return (
    <DialogPrimitive.Root open={open} onOpenChange={onOpenChange}>
      <DialogPrimitive.Portal>
        <DialogPrimitive.Overlay className="fixed inset-0 z-drawer bg-neutral-900/40" />
        <DialogPrimitive.Content
          className={cn(
            'fixed top-0 z-drawer flex h-full w-full max-w-md flex-col border-border bg-surface p-6 shadow-e3 focus:outline-none',
            side === 'end' ? 'end-0 border-s' : 'start-0 border-e',
            className
          )}
        >
          <div className="mb-4 flex items-center justify-between">
            <DialogPrimitive.Title className="text-xl font-semibold text-content-primary">
              {title}
            </DialogPrimitive.Title>
            <DialogPrimitive.Close
              aria-label="إغلاق"
              className="rounded-sm text-content-muted hover:text-content-primary focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus"
            >
              ✕
            </DialogPrimitive.Close>
          </div>
          <div className="flex-1 overflow-auto">{children}</div>
          {footer ? <div className="mt-4 flex justify-end gap-2">{footer}</div> : null}
        </DialogPrimitive.Content>
      </DialogPrimitive.Portal>
    </DialogPrimitive.Root>
  );
}
