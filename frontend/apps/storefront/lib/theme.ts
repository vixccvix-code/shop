import { apiBaseUrl } from './api-base-url';

export type PublicIdentity = {
  storeName: string;
  logoUrl: string | null;
  logoSquareUrl: string | null;
  faviconUrl: string | null;
  brandColor: string;
  brandScale: Record<string, string>;
  fontFamily: string;
};

/** 03's defaults, which 11 §5.6 says the page falls back to if the settings cannot be read. */
export const fallbackIdentity: PublicIdentity = {
  storeName: 'متجري',
  logoUrl: null,
  logoSquareUrl: null,
  faviconUrl: null,
  brandColor: '#1F57BE',
  brandScale: {
    '50': '#EDF2FA',
    '100': '#CEDAF1',
    '200': '#A1B8E4',
    '300': '#7D9ED9',
    '400': '#5983CF',
    '500': '#3A6BC6',
    '600': '#1F57BE',
    '700': '#1B4DA7',
    '800': '#184290',
    '900': '#133472'
  },
  fontFamily: 'cairo'
};

/** 11 §5: the identity is read on the server, never fetched from the client, so the first paint is correct. */
export async function fetchPublicIdentity(): Promise<PublicIdentity> {
  try {
    const response = await fetch(`${apiBaseUrl}/api/v1/settings/public`, { cache: 'no-store' });

    if (!response.ok) {
      return fallbackIdentity;
    }

    const body = (await response.json()) as { identity: PublicIdentity };

    return body.identity ?? fallbackIdentity;
  } catch {
    // 11 §5.6: fail closed on the defaults rather than a blank page.
    return fallbackIdentity;
  }
}

export function fontClassName(family: string): string {
  return family === 'ibm_plex_sans_arabic'
    ? 'font-ibm-plex-sans-arabic'
    : family === 'tajawal'
      ? 'font-tajawal'
      : 'font-cairo';
}

/** Only the chosen family's Arabic subset is preloaded, which is what 11 §5.4 asks for. */
export function fontPreloadHref(family: string): string {
  const file = family === 'ibm_plex_sans_arabic'
    ? 'ibm-plex-sans-arabic-arabic-400.woff2'
    : family === 'tajawal'
      ? 'tajawal-arabic-400.woff2'
      : 'cairo-arabic-400.woff2';

  return `/fonts/${file}`;
}

/**
 * 11 §5.1: the brand scale arrives derived from the server and is written as CSS variables in a style
 * tag in the head, before any stylesheet is applied, so there is no flash of the default colour.
 */
export function buildThemeCss(identity: PublicIdentity): string {
  const variables = Object.entries(identity.brandScale)
    .map(([step, value]) => `--brand-${step}:${value};`)
    .join('');

  return `:root{${variables}--brand:${identity.brandColor};--brand-hover:${identity.brandScale['700']};--brand-soft:${identity.brandScale['50']};}`;
}
