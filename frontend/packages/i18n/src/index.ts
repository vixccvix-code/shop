import ar from './ar.json';
import en from './en.json';

export type Locale = 'ar' | 'en';

export const messages = { ar, en } as const;

/** Dotted-key lookup with the Arabic source as the fallback (01 §4 rule 7). */
export function t(path: string, locale: Locale = 'ar'): string {
  const read = (dictionary: unknown): string | undefined =>
    path.split('.').reduce<unknown>((node, key) => {
      if (node && typeof node === 'object' && key in node) {
        return (node as Record<string, unknown>)[key];
      }
      return undefined;
    }, dictionary) as string | undefined;

  return read(messages[locale]) ?? read(messages.ar) ?? path;
}
