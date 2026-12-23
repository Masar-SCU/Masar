import * as React from 'react';
import { cn } from '../../lib/utils';

export type TactileTileState = 'default' | 'selected' | 'correct' | 'incorrect';

export interface TactileTileProps extends React.ButtonHTMLAttributes<HTMLButtonElement> {
  state?: TactileTileState;
}

const tileStyles: Record<TactileTileState, string> = {
  default:
    'bg-neutral-surface border-neutral-300 text-neutral-text shadow-lip-neutral active:shadow-[0_2px_0_var(--masar-lip-neutral)] hover:bg-neutral-50 ' +
    'dark:border-neutral-500 dark:text-neutral-100 dark:shadow-[0_4px_0_#334155] dark:active:shadow-[0_2px_0_#334155] dark:hover:bg-neutral-700',
  selected:
    'bg-brand-50 border-brand-600 text-brand-700 shadow-lip-brand active:shadow-[0_2px_0_var(--masar-lip-brand)] ' +
    'dark:bg-brand-950 dark:border-brand-500 dark:text-brand-200 dark:shadow-[0_4px_0_#0F766E] dark:active:shadow-[0_2px_0_#0F766E]',
  correct:
    'bg-success-50 border-success-700 text-success-800 shadow-lip-success active:shadow-[0_2px_0_var(--masar-lip-success)] ' +
    'dark:bg-success-900 dark:border-success-600 dark:text-success-100 dark:shadow-[0_4px_0_#15803D] dark:active:shadow-[0_2px_0_#15803D]',
  incorrect:
    'bg-error-50 border-error-700 text-error-800 shadow-lip-danger active:shadow-[0_2px_0_var(--masar-lip-error)] ' +
    'dark:bg-error-900 dark:border-error-600 dark:text-error-100 dark:shadow-[0_4px_0_#B91C1C] dark:active:shadow-[0_2px_0_#B91C1C]',
};

/**
 * Tactile exercise option / pair / token tile.
 * Omits direct 1-9 character-key shortcut badges per WCAG 2.1 SC 2.1.4.
 */
export const TactileTile = React.forwardRef<HTMLButtonElement, TactileTileProps>(
  ({ state = 'default', className, children, type = 'button', ...props }, ref) => {
    return (
      <button
        ref={ref}
        type={type}
        aria-pressed={state === 'selected' ? 'true' : undefined}
        className={cn(
          'inline-flex items-center justify-center rounded-xl border-2 px-5 py-3 text-b2 font-bold transition-all select-none',
          'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 focus-visible:ring-offset-2 dark:focus-visible:ring-offset-neutral-900',
          'motion-safe:active:translate-y-[2px] motion-reduce:transition-none motion-reduce:transform-none',
          'disabled:opacity-50 disabled:cursor-not-allowed disabled:shadow-none',
          tileStyles[state],
          className
        )}
        {...props}
      >
        {children}
      </button>
    );
  }
);

TactileTile.displayName = 'TactileTile';
