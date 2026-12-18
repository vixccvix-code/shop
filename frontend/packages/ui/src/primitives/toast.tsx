import * as ToastPrimitive from '@radix-ui/react-toast';
import type { ReactNode } from 'react';
import { cn } from '../lib/cn';

export interface ToastProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  description?: string;
  tone?: 'neutral' | 'success' | 'danger';
  children?: ReactNode;
}

const tones: Record<NonNullable<ToastProps['tone']>, string> = {
  neutral: 'border-border bg-surface text-content-primary',
  success: 'border-success-600 bg-success-50 text-success-700',
  danger: 'border-danger-600 bg-danger-50 text-danger-700'
};

export function Toast({ open, onOpenChange, title, description, tone = 'neutral' }: ToastProps) {
  return (
    <ToastPrimitive.Provider>
      <ToastPrimitive.Root
        open={open}
        onOpenChange={onOpenChange}
        duration={5000}
        className={cn('rounded-lg border p-4 shadow-e2', tones[tone])}
      >
        <ToastPrimitive.Title className="text-base font-semibold">{title}</ToastPrimitive.Title>
        {description ? (
          <ToastPrimitive.Description className="mt-1 text-sm">{description}</ToastPrimitive.Description>
        ) : null}
        <ToastPrimitive.Close aria-label="إغلاق" className="absolute end-2 top-2 text-content-muted">
          ✕
        </ToastPrimitive.Close>
      </ToastPrimitive.Root>
      <ToastPrimitive.Viewport className="fixed bottom-4 end-4 z-toast flex w-full max-w-sm flex-col gap-2" />
    </ToastPrimitive.Provider>
  );
}
