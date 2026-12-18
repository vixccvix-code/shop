import { clsx, type ClassValue } from 'clsx';
import { twMerge } from 'tailwind-merge';

/** Merge Tailwind classes without duplicate-token conflicts (03 §6.3: className is always accepted). */
export function cn(...inputs: ClassValue[]): string {
  return twMerge(clsx(inputs));
}
