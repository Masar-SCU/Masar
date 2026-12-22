import * as React from 'react';
import { cn } from '../../lib/utils';

export type TactileTileState = 'default' | 'selected' | 'correct' | 'incorrect';

export interface TactileTileProps extends React.ButtonHTMLAttributes<HTMLButtonElement> {
  state?: TactileTileState;
}

const tileStyles: Record<TactileTileState, string> = {
  default:
    'bg-neutral-surface border-neutral-300 text-neutral-text shadow-lip-neutral hover:bg-neutral-50 ' +
    'dark:border-neutral-700 dark:hover:bg-neutral-700',
  selected:
    'bg-brand-50 border-brand-600 text-brand-700 shadow-lip-brand ' +
    'dark:bg-brand-800 dark:border-brand-400 dark:text-brand-100',
  correct:
    'bg-success-50 border-success-700 text-success-800 shadow-lip-success ' +
    'dark:bg-success-900 dark:border-success-400 dark:text-success-100',
  incorrect:
    'bg-error-50 border-error-700 text-error-800 shadow-lip-danger ' +
    'dark:bg-error-900 dark:border-error-400 dark:text-error-100',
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
