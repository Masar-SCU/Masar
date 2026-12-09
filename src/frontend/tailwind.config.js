/** @type {import('tailwindcss').Config} */
export default {
  content: ["./index.html", "./src/**/*.{js,ts,jsx,tsx}"],
  theme: {
    extend: {
      // 🎨 COLORS
      colors: {
        // BRAND — Teal (LOCKED per #60 / docs/13 §10)
        brand: {
          50: "#E6F7F5", // Light tint
          100: "#CCFBF1", // Subtle tint (avatars, badges)
          500: "#14B8A6", // Medium teal (focus rings)
          600: "#0D9488", // ⭐ Primary Teal (Main Brand Color, locked)
          700: "#0F766E", // AA text on white / Hover / Active / Focus border
          800: "#115E59", // Active outline text
        },

        // 🔵 ACCENT — Blue (charts, info indicators, data visualizations)
        accent: {
          DEFAULT: "#2563EB",
          50: "#EFF6FF",
          100: "#DBEAFE",
          600: "#2563EB", // Accent Blue (locked)
          700: "#1D4ED8",
        },

        // ✅ SUCCESS — Forest (WCAG AA semantic)
        success: {
          DEFAULT: "#15803D",
          50: "#F0FDF4",
          100: "#DCFCE7",
          600: "#15803D", // Success Forest (locked)
          700: "#166534",
        },

        // ⚠️ WARNING — Amber (WCAG AA semantic)
        warning: {
          DEFAULT: "#D97706",
          50: "#FFFBEB",
          100: "#FEF3C7",
          600: "#D97706", // Warning Amber (locked)
          700: "#B45309",
        },

        // 🏢 NEUTRAL
        neutral: {
          background: "#F8FAFC",
          surface: "#FFFFFF",
          border: "#E2E8F0",
          muted: "#64748B",
          text: "#0F172A",
          50: "#F8FAFC",
          100: "#F1F5F9",
          200: "#E2E8F0",
          300: "#CBD5E1",
          400: "#94A3B8",
          500: "#64748B",
          600: "#475569",
          700: "#334155",
          800: "#1E293B",
          900: "#0F172A",
        },

        // 🚨 ERROR / DESTRUCTIVE
        error: {
          DEFAULT: "#B91C1C",
          100: "#FEE2E2",
          700: "#B91C1C",
          800: "#991B1B",
          bg: "#FEF2F2",
        },

        // 🚦 SEVERITY (Gap Engine) — WCAG AA Validated
        severity: {
          critical: {
            DEFAULT: "#B91C1C",
            bg: "#FEF2F2",
            border: "#FCA5A5",
            800: "#991B1B",
          },
          moderate: {
            DEFAULT: "#C2410C",
            bg: "#FFF7ED",
            border: "#FDBA74",
            800: "#9A3412",
          },
          minor: {
            DEFAULT: "#A16207",
            bg: "#FEFCE8",
            border: "#FDE047",
            800: "#854D0E",
          },
          met: {
            DEFAULT: "#15803D",
            bg: "#F0FDF4",
            border: "#86EFAC",
            800: "#166534",
          },
          strength: {
            DEFAULT: "#9333EA",
            bg: "#FAF5FF",
            border: "#D8B4FE",
            800: "#7E22CE",
          },
        },

        // 🧭 ATOMIC PATH NODE SURFACES — 6 displayState tokens (docs/13 §3)
        // Each state pairs a distinct surface + border + ink so state is never color-only.
        node: {
          learned: { surface: "#CCFBF1", border: "#0F766E", ink: "#0F766E" },
          assumed: { surface: "#F1F5F9", border: "#64748B", ink: "#475569" },
          current: { surface: "#E6F7F5", border: "#0D9488", ink: "#0F766E" },
          available: { surface: "#FFFFFF", border: "#334155", ink: "#0F172A" },
          shaky: { surface: "#FFFBEB", border: "#D97706", ink: "#B45309" },
          locked: { surface: "#F1F5F9", border: "#CBD5E1", ink: "#64748B" },
        },
      },

      // ✍️ TYPOGRAPHY
      fontFamily: {
        sans: ['"Thmanyah Sans"', "Inter", "Cairo", "system-ui", "sans-serif"],
      },
      fontSize: {
        h1: ["32px", { lineHeight: "40px", fontWeight: "700" }],
        h2: ["24px", { lineHeight: "32px", fontWeight: "600" }],
        h3: ["20px", { lineHeight: "28px", fontWeight: "600" }],
        h4: ["18px", { lineHeight: "26px", fontWeight: "600" }],
        b1: ["16px", { lineHeight: "24px", fontWeight: "400" }],
        b2: ["14px", { lineHeight: "20px", fontWeight: "400" }],
        b3: ["12px", { lineHeight: "18px", fontWeight: "400" }],
        body: ["14px", { lineHeight: "20px", fontWeight: "400" }],
        small: ["12px", { lineHeight: "18px", fontWeight: "400" }],
        label: ["12px", { lineHeight: "16px", fontWeight: "500" }],
        button: ["14px", { lineHeight: "20px", fontWeight: "600" }],
        caption: ["12px", { lineHeight: "16px", fontWeight: "400" }],
      },

      // 🔲 BORDER RADIUS
      borderRadius: {
        md: "8px",
        lg: "12px",
      },
    },
  },
  plugins: [],
};
