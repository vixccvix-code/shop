import type { Config } from 'tailwindcss';

const steps = ['50', '100', '200', '300', '400', '500', '600', '700', '800', '900'] as const;

const scale = (name: string): Record<string, string> =>
  Object.fromEntries(steps.map((step) => [step, `var(--${name}-${step})`]));

/**
 * 03-design-system.md as a Tailwind preset (T006).
 *
 * Structural scales are replaced rather than extended on purpose: if only tokens exist, a raw
 * value has nowhere to come from, which is what 03 §6.1 asks for. Colours resolve to CSS
 * variables so BR-8 can override the brand scale at runtime without touching components.
 */
const preset: Partial<Config> = {
  theme: {
    // 03 §2 breakpoints
    screens: {
      sm: '360px',
      md: '768px',
      lg: '1024px',
      xl: '1280px',
      '2xl': '1536px'
    },
    // 03 §2 spacing scale (px values, Tailwind keys)
    spacing: {
      '0': '0px',
      '0.5': '2px',
      '1': '4px',
      '1.5': '6px',
      '2': '8px',
      '3': '12px',
      '4': '16px',
      '5': '20px',
      '6': '24px',
      '8': '32px',
      '10': '40px',
      '12': '48px',
      '16': '64px',
      '20': '80px',
      '24': '96px'
    },
    // 03 §2 radius
    borderRadius: {
      none: '0px',
      sm: 'var(--radius-sm)',
      md: 'var(--radius-md)',
      lg: 'var(--radius-lg)',
      xl: 'var(--radius-xl)',
      '2xl': 'var(--radius-2xl)',
      full: 'var(--radius-full)'
    },
    // 03 §2 elevation
    boxShadow: {
      e0: 'var(--shadow-e0)',
      e1: 'var(--shadow-e1)',
      e2: 'var(--shadow-e2)',
      e3: 'var(--shadow-e3)'
    },
    // 03 §2 motion
    transitionDuration: {
      fast: 'var(--motion-fast)',
      base: 'var(--motion-base)',
      slow: 'var(--motion-slow)'
    },
    transitionTimingFunction: {
      standard: 'var(--easing-standard)'
    },
    // 03 §2 z-index
    zIndex: {
      auto: 'auto',
      dropdown: 'var(--z-dropdown)',
      sticky: 'var(--z-sticky)',
      drawer: 'var(--z-drawer)',
      modal: 'var(--z-modal)',
      toast: 'var(--z-toast)'
    },
    extend: {
      colors: {
        brand: scale('brand'),
        accent: scale('accent'),
        danger: scale('danger'),
        success: scale('success'),
        warning: scale('warning'),
        neutral: scale('neutral'),
        // semantic tokens (03 §3)
        page: 'var(--bg-page)',
        surface: 'var(--bg-surface)',
        subtle: 'var(--bg-subtle)',
        border: 'var(--border)',
        content: {
          primary: 'var(--text-primary)',
          secondary: 'var(--text-secondary)',
          muted: 'var(--text-muted)'
        },
        price: 'var(--price)',
        focus: 'var(--focus-ring)'
      },
      fontFamily: {
        arabic: 'var(--font-arabic)',
        latin: 'var(--font-latin)'
      }
    }
  }
};

export default preset;
