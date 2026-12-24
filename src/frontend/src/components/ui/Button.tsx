import * as React from 'react';
import { Loader2 } from 'lucide-react';
import { cn } from '../../lib/utils';

export interface ButtonProps extends React.ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: 'primary' | 'secondary' | 'outline' | 'destructive' | 'success' | 'ghost';
  size?: 'sm' | 'md' | 'lg';
  isLoading?: boolean;
  leftIcon?: React.ReactNode;
  rightIcon?: React.ReactNode;
}

export const Button = React.forwardRef<HTMLButtonElement, ButtonProps>(
  (
    {
      className,
      variant = 'primary',
      size = 'md',
      isLoading = false,
      leftIcon,
      rightIcon,
      disabled,
      children,
      type = 'button',
      ...props
    },
    ref
  ) => {
    const isDisabled = disabled || isLoading;

    const baseStyles =
      'inline-flex items-center justify-center font-bold uppercase tracking-wide rounded-xl border-2 transition-all select-none ' +
      'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[var(--masar-brand-ring)] focus-visible:ring-offset-2 ' +
      'dark:focus-visible:ring-brand-400 dark:focus-visible:ring-offset-neutral-900 ' +
      'motion-safe:active:translate-y-[2px] motion-reduce:transition-none motion-reduce:transform-none ' +
      'disabled:opacity-50 disabled:cursor-not-allowed disabled:pointer-events-none disabled:shadow-none disabled:translate-y-0 ' +
      'dark:disabled:opacity-100 dark:disabled:bg-neutral-700 dark:disabled:border-neutral-700 dark:disabled:text-neutral-400 dark:disabled:shadow-none';

    const variants = {
      primary:
        'bg-brand-700 border-brand-800 text-white shadow-lip-brand active:shadow-[0_2px_0_var(--masar-lip-brand)] ' +
        'dark:bg-brand-400 dark:border-brand-400 dark:text-neutral-900 dark:shadow-[0_4px_0_#0D9488] dark:active:shadow-[0_2px_0_#0D9488]',
      secondary:
        'bg-brand-50 border-brand-600 text-brand-700 shadow-lip-neutral active:shadow-[0_2px_0_var(--masar-lip-neutral)] ' +
        'dark:bg-neutral-surface dark:border-brand-500 dark:text-brand-300 dark:shadow-[0_4px_0_#0F766E] dark:active:shadow-[0_2px_0_#0F766E]',
      outline:
        'bg-neutral-surface border-neutral-300 text-brand-700 shadow-lip-neutral active:shadow-[0_2px_0_var(--masar-lip-neutral)] ' +
        'dark:border-neutral-500 dark:text-brand-300 dark:shadow-[0_4px_0_#334155] dark:active:shadow-[0_2px_0_#334155]',
      destructive:
        'bg-error-700 border-error-800 text-white shadow-lip-danger focus-visible:ring-error-700 active:shadow-[0_2px_0_var(--masar-lip-error)] ' +
        'dark:bg-error-400 dark:border-error-400 dark:text-neutral-900 dark:shadow-[0_4px_0_#DC2626] dark:focus-visible:ring-error-400 dark:active:shadow-[0_2px_0_#DC2626]',
      success:
        'bg-success-700 border-success-800 text-white shadow-lip-success focus-visible:ring-success-700 active:shadow-[0_2px_0_var(--masar-lip-success)] ' +
        'dark:bg-success-400 dark:border-success-400 dark:text-neutral-900 dark:shadow-[0_4px_0_#16A34A] dark:focus-visible:ring-success-400 dark:active:shadow-[0_2px_0_#16A34A]',
      ghost:
        'bg-neutral-200 border-neutral-300 text-neutral-600 shadow-lip-neutral active:shadow-[0_2px_0_var(--masar-lip-neutral)] ' +
        'dark:bg-neutral-800 dark:border-neutral-600 dark:text-neutral-200 dark:shadow-[0_4px_0_#334155] dark:active:shadow-[0_2px_0_#334155]',
    };

    const sizes = {
      sm: 'text-small px-3.5 py-1.5 gap-1.5 min-h-[34px]',
      md: 'text-button px-5 py-2.5 gap-2 min-h-[44px]',
      lg: 'text-button px-7 py-3 gap-2.5 min-h-[50px]',
    };

    return (
      <button
        ref={ref}
        type={type}
        disabled={isDisabled}
        aria-busy={isLoading ? 'true' : undefined}
        className={cn(baseStyles, variants[variant], sizes[size], className)}
        {...props}
      >
        {isLoading ? (
          <Loader2 className="h-4 w-4 animate-spin motion-reduce:animate-none text-current" aria-hidden="true" />
        ) : (
          leftIcon && <span className="inline-flex shrink-0" aria-hidden="true">{leftIcon}</span>
        )}
        <span>{children}</span>
        {!isLoading && rightIcon && (
          <span className="inline-flex shrink-0" aria-hidden="true">{rightIcon}</span>
        )}
      </button>
    );
  }
);

Button.displayName = 'Button';
