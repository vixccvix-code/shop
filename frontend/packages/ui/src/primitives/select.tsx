import * as SelectPrimitive from '@radix-ui/react-select';
import { useId } from 'react';
import { cn } from '../lib/cn';

export interface SelectOption {
  value: string;
  label: string;
  disabled?: boolean;
}

export interface SelectProps {
  label?: string;
  placeholder?: string;
  options: SelectOption[];
  value?: string;
  defaultValue?: string;
  disabled?: boolean;
  invalid?: boolean;
  onValueChange?: (value: string) => void;
  className?: string;
}

export function Select({
  label,
  placeholder = 'اختر…',
  options,
  value,
  defaultValue,
  disabled,
  invalid = false,
  onValueChange,
  className
}: SelectProps) {
  const id = useId();

  return (
    <div className={cn('flex flex-col gap-1', className)}>
      {label ? (
        <label htmlFor={id} className="text-sm font-medium text-content-secondary">
          {label}
        </label>
      ) : null}
      <SelectPrimitive.Root
        value={value}
        defaultValue={defaultValue}
        disabled={disabled}
        onValueChange={onValueChange}
      >
        <SelectPrimitive.Trigger
          id={id}
          aria-invalid={invalid || undefined}
          className={cn(
            'flex h-10 w-full items-center justify-between rounded-md border border-border bg-surface px-3 text-base text-content-primary focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus disabled:cursor-not-allowed disabled:opacity-50',
            invalid && 'border-danger-600'
          )}
        >
          {/* The label is resolved here rather than left to Radix's Value, so the chosen option shows in
              the server-rendered HTML as well as after hydration. */}
          <span className="truncate text-start">
            {options.find((option) => option.value === (value ?? defaultValue))?.label ?? placeholder}
          </span>
          <SelectPrimitive.Icon aria-hidden="true">▾</SelectPrimitive.Icon>
        </SelectPrimitive.Trigger>
        <SelectPrimitive.Portal>
          <SelectPrimitive.Content
            position="popper"
            className="z-dropdown min-w-24 overflow-hidden rounded-md border border-border bg-surface shadow-e2"
          >
          <SelectPrimitive.Viewport className="p-1">
            {options.map((option) => (
              <SelectPrimitive.Item
                key={option.value}
                value={option.value}
                disabled={option.disabled}
                className="cursor-pointer rounded-sm px-2 py-1.5 text-base text-content-primary outline-none data-[highlighted]:bg-subtle data-[disabled]:cursor-not-allowed data-[disabled]:opacity-50"
              >
                <SelectPrimitive.ItemText>{option.label}</SelectPrimitive.ItemText>
              </SelectPrimitive.Item>
            ))}
          </SelectPrimitive.Viewport>
          </SelectPrimitive.Content>
        </SelectPrimitive.Portal>
      </SelectPrimitive.Root>
    </div>
  );
}
