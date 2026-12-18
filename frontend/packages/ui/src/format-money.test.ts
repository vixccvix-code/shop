import { describe, expect, it } from 'vitest';
import { DEFAULT_CURRENCY, formatMoney } from './format-money';

/** Intl adds RLM/LRM marks and a non-breaking space; strip them so the assertion is about the money. */
const normalise = (value: string) => value.replace(/[\u200e\u200f]/g, '').replace(/\u00a0/g, ' ');

describe('formatMoney', () => {
  it('defaults to Egyptian pounds with Arabic-Indic digits', () => {
    expect(DEFAULT_CURRENCY).toBe('EGP');
    expect(normalise(formatMoney(99))).toBe('٩٩٫٠٠ ج.م.');
  });

  it('accepts another currency', () => {
    expect(normalise(formatMoney(99, { currency: 'SAR' }))).toBe('٩٩٫٠٠ ر.س.');
  });

  it('can render Latin digits for the numbering_system setting', () => {
    expect(normalise(formatMoney(99, { numberingSystem: 'latn' }))).toBe('99.00 ج.م.');
  });

  it('formats thousands and decimals the Arabic way', () => {
    expect(normalise(formatMoney(1234.5))).toBe('١٬٢٣٤٫٥٠ ج.م.');
  });

  it('keeps zero and negatives intact', () => {
    expect(normalise(formatMoney(0))).toBe('٠٫٠٠ ج.م.');
    expect(normalise(formatMoney(-12.5))).toContain('١٢٫٥٠');
  });
});
