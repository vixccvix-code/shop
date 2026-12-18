'use client';

import { useEffect, useState } from 'react';
import { formatDate, formatDateTime, parseDateInput } from '../format-date';
import { Input } from './input';

/**
 * A date field that shows dd/mm/yyyy whatever the machine's locale is. A native date input formats itself
 * from the browser's locale and cannot be told otherwise, which is how an Arabic admin ended up showing
 * mm/dd/yyyy.
 */
export function DateField({
  value,
  onChange,
  withTime = false,
  className,
  placeholder
}: {
  value: string | null;
  onChange: (iso: string | null) => void;
  withTime?: boolean;
  className?: string;
  placeholder?: string;
}) {
  const [text, setText] = useState(() => (withTime ? formatDateTime(value) : formatDate(value)));
  const [invalid, setInvalid] = useState(false);

  // The parent can change the value (a row being edited), so the text follows it when it does.
  useEffect(() => {
    setText(withTime ? formatDateTime(value) : formatDate(value));
    setInvalid(false);
  }, [value, withTime]);

  return (
    <Input
      dir="ltr"
      value={text}
      placeholder={placeholder ?? (withTime ? 'dd/mm/yyyy hh:mm' : 'dd/mm/yyyy')}
      invalid={invalid}
      className={className}
      onChange={(event) => {
        const next = event.target.value;
        setText(next);

        if (next.trim() === '') {
          setInvalid(false);
          onChange(null);
          return;
        }

        const parsed = parseDateInput(next);
        setInvalid(parsed === null);

        // A value that cannot be parsed clears the field's value as well as marking it red: keeping the
        // previous date would save something the admin can no longer see, and a coupon window that ends at
        // the wrong moment is worse than one that has to be retyped.
        onChange(parsed === null ? null : parsed.toISOString());
      }}
    />
  );
}
