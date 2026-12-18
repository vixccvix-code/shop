import * as SwitchPrimitive from '@radix-ui/react-switch';
import { useId } from 'react';
import { cn } from '../lib/cn';

export interface SwitchProps {
  /** Visible label. Omit it inside a table cell and pass ariaLabel instead. */
  label?: string;
  ariaLabel?: string;
  checked?: boolean;
  defaultChecked?: boolean;
  disabled?: boolean;
  onCheckedChange?: (checked: boolean) => void;
  className?: string;
}

export function Switch({ label, ariaLabel, checked, defaultChecked, disabled, onCheckedChange, className }: SwitchProps) {
  const id = useId();

  return (
    <div className={cn('flex items-center gap-2', className)}>
      {/*
        The thumb is positioned with justify-start/justify-end rather than translate, so the
        travel direction follows the writing direction (01 §5: no left/right, RTL first).
      */}
      <SwitchPrimitive.Root
        id={id}
        aria-label={ariaLabel}
        checked={checked}
        defaultChecked={defaultChecked}
        disabled={disabled}
        onCheckedChange={onCheckedChange}
        className="flex h-6 w-12 shrink-0 items-center justify-start rounded-full bg-neutral-300 px-0.5 transition-colors duration-fast focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus disabled:cursor-not-allowed disabled:opacity-50 data-[state=checked]:justify-end data-[state=checked]:bg-brand-600"
      >
        <SwitchPrimitive.Thumb className="block h-5 w-5 rounded-full bg-surface shadow-e1" />
      </SwitchPrimitive.Root>
      {label ? (
        <label htmlFor={id} className="text-base text-content-primary">
          {label}
        </label>
      ) : null}
    </div>
  );
}
