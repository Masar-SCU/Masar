/** @type {import('tailwindcss').Config} */
export default {
  darkMode: 'class',
  content: [
    "./index.html",
    "./src/**/*.{js,ts,jsx,tsx}",
  ],
  theme: {
    extend: {
      colors: {
        // BRAND — Teal (locked, Tailwind shifted: 600 UI, 700 AA white-text face, 800 lip)
        brand: {
          50:  '#E6F7F5',
          100: '#CCFBF1',
          200: '#99F6E4',
          300: '#5EEAD4',
          400: '#2DD4BF',
          500: '#14B8A6',
          600: '#0D9488',
          700: '#0F766E',
          800: '#115E59',
          900: '#134E4A',
          950: '#042F2E',
        },

        // ACCENT — Blue (charts, info, XP, checkpoint hexagon)
        accent: {
          50:  '#EFF6FF',
          100: '#DBEAFE',
          200: '#BFDBFE',
          300: '#93C5FD',
          400: '#60A5FA',
          500: '#3B82F6',
          600: '#2563EB',
          700: '#1D4ED8',
          800: '#1E40AF',
          900: '#1E3A8A',
        },

        // SEMANTIC — Forest / Amber / Crimson
        success: {
          50:  '#F0FDF4',
          100: '#DCFCE7',
          300: '#86EFAC',
          400: '#4ADE80',
          600: '#16A34A',
          700: '#15803D',
          800: '#166534',
          900: '#14532D',
        },
        warning: {
          50:  '#FFFBEB',
          100: '#FEF3C7',
          300: '#FCD34D',
          400: '#FBBF24',
          600: '#D97706',
          700: '#B45309',
          800: '#92400E',
          900: '#78350F',
        },
        error: {
          DEFAULT: '#B91C1C',
          50:  '#FEF2F2',
          100: '#FEE2E2',
          300: '#FCA5A5',
          400: '#F87171',
          600: '#DC2626',
          700: '#B91C1C',
          800: '#991B1B',
          900: '#7F1D1D',
          bg:  '#FEF2F2',
        },

        // NEUTRAL — Slate + semantic CSS variable surfaces
        neutral: {
          background: 'var(--masar-bg-canvas)',
          surface:    'var(--masar-bg-surface)',
          elevated:   'var(--masar-bg-elevated)',
          border:     'var(--masar-border-default)',
          muted:      'var(--masar-text-muted)',
          text:       'var(--masar-text-primary)',
          50:         '#F8FAFC',
          100:        '#F1F5F9',
          200:        '#E2E8F0',
          300:        '#CBD5E1',
          400:        '#94A3B8',
          500:        '#64748B',
          600:        '#475569',
          700:        '#334155',
          800:        '#1E293B',
          900:        '#0F172A',
          950:        '#020617',
        },

        // SEVERITY (Gap Engine) — WCAG AA validated
        severity: {
          critical: { DEFAULT: '#B91C1C', bg: '#FEF2F2', border: '#FCA5A5', 800: '#991B1B' },
          moderate: { DEFAULT: '#C2410C', bg: '#FFF7ED', border: '#FDBA74', 800: '#9A3412' },
          minor:    { DEFAULT: '#A16207', bg: '#FEFCE8', border: '#FDE047', 800: '#854D0E' },
          met:      { DEFAULT: '#15803D', bg: '#F0FDF4', border: '#86EFAC', 800: '#166534' },
          strength: { DEFAULT: '#9333EA', bg: '#FAF5FF', border: '#D8B4FE', 800: '#7E22CE' },
        },
      },

      fontFamily: {
        sans: ['"Thmanyah Sans"', 'Cairo', 'system-ui', 'sans-serif'],
        mono: ['"JetBrains Mono"', '"Fira Code"', 'ui-monospace', 'SFMono-Regular', 'monospace'],
      },
      fontSize: {
        'h1':      ['32px', { lineHeight: '40px', fontWeight: '700' }],
        'h2':      ['24px', { lineHeight: '32px', fontWeight: '600' }],
        'h3':      ['20px', { lineHeight: '28px', fontWeight: '600' }],
        'h4':      ['18px', { lineHeight: '26px', fontWeight: '600' }],
        'b1':      ['16px', { lineHeight: '24px', fontWeight: '400' }],
        'b2':      ['14px', { lineHeight: '20px', fontWeight: '400' }],
        'b3':      ['12px', { lineHeight: '18px', fontWeight: '400' }],
        'body':    ['14px', { lineHeight: '20px', fontWeight: '400' }],
        'small':   ['12px', { lineHeight: '18px', fontWeight: '400' }],
        'label':   ['12px', { lineHeight: '16px', fontWeight: '500' }],
        'button':  ['14px', { lineHeight: '20px', fontWeight: '700' }],
        'caption': ['12px', { lineHeight: '16px', fontWeight: '400' }],
      },
      borderRadius: {
        'md': '8px',
        'lg': '12px',
        'xl': '16px',
        '2xl': '20px',
      },
      boxShadow: {
        'lip-brand':   '0 4px 0 var(--masar-lip-brand)',
        'lip-neutral': '0 4px 0 var(--masar-lip-neutral)',
        'lip-accent':  '0 4px 0 var(--masar-lip-accent)',
        'lip-success': '0 4px 0 var(--masar-lip-success)',
        'lip-danger':  '0 4px 0 var(--masar-lip-error)',
        'lip-node':    '0 6px 0 var(--masar-lip-brand)',
        'bubble':      '0 6px 16px rgba(15, 23, 42, 0.14)',
      },
    },
  },
  plugins: [],
};
