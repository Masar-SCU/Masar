import * as React from 'react';
import { Moon, Sun } from 'lucide-react';
import { cn } from '../../lib/utils';

export const THEME_STORAGE_KEY = 'masar-theme';

export function ThemeToggle({ className }: { className?: string }) {
  const [isDark, setIsDark] = React.useState<boolean>(() =>
    typeof document !== 'undefined' && document.documentElement.classList.contains('dark')
  );

  const toggle = () => {
    const next = !isDark;
    setIsDark(next);
    document.documentElement.classList.toggle('dark', next);
    try {
      localStorage.setItem(THEME_STORAGE_KEY, next ? 'dark' : 'light');
    } catch {
      // ignore storage errors in restricted browsing contexts
    }
  };

  return (
    <button
      type="button"
      onClick={toggle}
      aria-label={isDark ? 'Switch to light mode' : 'Switch to dark mode'}
      aria-pressed={isDark}
      className={cn(
        'inline-flex items-center gap-2 rounded-full border-2 border-neutral-border bg-neutral-surface px-3.5 py-1.5 text-small font-bold text-neutral-text transition-colors',
        'hover:border-neutral-300 dark:hover:border-neutral-600 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 focus-visible:ring-offset-2 dark:focus-visible:ring-offset-neutral-900',
        className
      )}
    >
      {isDark ? (
        <>
          <Sun className="h-4 w-4 text-warning-400" aria-hidden="true" />
          <span>Light</span>
        </>
      ) : (
        <>
          <Moon className="h-4 w-4 text-brand-700" aria-hidden="true" />
          <span>Dark</span>
        </>
      )}
    </button>
  );
}
