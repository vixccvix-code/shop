export const DEFAULT_CURRENCY = 'EGP';
export const DEFAULT_LOCALE = 'ar-EG';

export type NumberingSystem = 'arab' | 'latn';

export interface FormatMoneyOptions {
  /** ISO 4217 code. Defaults to EGP because the store trades in Egyptian pounds only (BR-1). */
  currency?: string;
  locale?: string;
  /** Store setting numbering_system: Arabic-Indic digits (default) or Latin. */
  numberingSystem?: NumberingSystem;
}

const formatters = new Map<string, Intl.NumberFormat>();

/**
 * 03 §6.9: the single money formatter for the whole product. No component formats a price by hand
 * and no component writes the currency symbol as text.
 */
export function formatMoney(amount: number, options: FormatMoneyOptions = {}): string {
  const { currency = DEFAULT_CURRENCY, locale = DEFAULT_LOCALE, numberingSystem } = options;
  const cacheKey = `${locale}|${currency}|${numberingSystem ?? 'default'}`;

  let formatter = formatters.get(cacheKey);

  if (!formatter) {
    const formatOptions: Intl.NumberFormatOptions & { numberingSystem?: string } = {
      style: 'currency',
      currency
    };

    if (numberingSystem) {
      formatOptions.numberingSystem = numberingSystem;
    }

    formatter = new Intl.NumberFormat(locale, formatOptions);
    formatters.set(cacheKey, formatter);
  }

  return formatter.format(amount);
}
