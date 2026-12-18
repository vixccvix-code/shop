import * as CheckboxPrimitive from '@radix-ui/react-checkbox';
import { useId } from 'react';
import { cn } from '../lib/cn';

export interface CheckboxProps {
  /** Visible label. Omit it inside a table cell and pass ariaLabel instead. */
  label?: string;
  ariaLabel?: string;
  checked?: boolean;
  /** T106: a header checkbox is indeterminate when only some rows on the page are selected. */
  indeterminate?: boolean;
  defaultChecked?: boolean;
  disabled?: boolean;
  onCheckedChange?: (checked: boolean) => void;
  className?: string;
}

export function Checkbox({ label, ariaLabel, checked, indeterminate = false, defaultChecked, disabled, onCheckedChange, className }: CheckboxProps) {
  const id = useId();

  return (
    <div className={cn('flex items-center gap-2', className)}>
      <CheckboxPrimitive.Root
        id={id}
        aria-label={ariaLabel}
        checked={indeterminate ? 'indeterminate' : checked}
        defaultChecked={defaultChecked}
        disabled={disabled}
        onCheckedChange={(value) => onCheckedChange?.(value === true)}
        className="flex h-5 w-5 items-center justify-center rounded-sm border border-border bg-surface transition-colors duration-fast focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus disabled:cursor-not-allowed disabled:opacity-50 data-[state=checked]:border-brand-600 data-[state=checked]:bg-brand-600 data-[state=checked]:text-white data-[state=indeterminate]:border-brand-600 data-[state=indeterminate]:bg-brand-600 data-[state=indeterminate]:text-white"
      >
        <CheckboxPrimitive.Indicator>
          {indeterminate ? (
            <svg viewBox="0 0 16 16" className="h-3 w-3" fill="none" stroke="currentColor" strokeWidth="2.5">
              <path d="M3.5 8h9" strokeLinecap="round" />
            </svg>
          ) : (
            <svg viewBox="0 0 16 16" className="h-3 w-3" fill="none" stroke="currentColor" strokeWidth="2.5">
              <path d="M3 8.5 6.5 12 13 4.5" strokeLinecap="round" strokeLinejoin="round" />
            </svg>
          )}
        </CheckboxPrimitive.Indicator>
      </CheckboxPrimitive.Root>
      {label ? (
        <label htmlFor={id} className="text-base text-content-primary">
          {label}
        </label>
      ) : null}
    </div>
  );
}
