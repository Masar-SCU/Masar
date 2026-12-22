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
      'disabled:opacity-50 disabled:cursor-not-allowed disabled:pointer-events-none disabled:shadow-none disabled:translate-y-0';

    const variants = {
      primary:
        'bg-brand-700 border-[var(--masar-brand-fill-outline)] text-white shadow-lip-brand hover:bg-brand-800 active:shadow-[0_2px_0_var(--masar-lip-brand)]',
      secondary:
        'bg-brand-50 border-brand-600 text-brand-700 shadow-lip-neutral hover:bg-brand-100 ' +
        'dark:bg-brand-900 dark:border-brand-400 dark:text-brand-300 dark:hover:bg-brand-800 active:shadow-[0_2px_0_var(--masar-lip-neutral)]',
      outline:
        'bg-neutral-surface border-neutral-300 text-brand-700 shadow-lip-neutral hover:bg-neutral-50 ' +
        'dark:border-neutral-600 dark:text-brand-400 dark:hover:bg-neutral-700 active:shadow-[0_2px_0_var(--masar-lip-neutral)]',
      destructive:
        'bg-error-700 border-error-800 text-white shadow-lip-danger hover:bg-error-800 focus-visible:ring-error-700 active:shadow-[0_2px_0_var(--masar-lip-error)]',
      success:
        'bg-success-700 border-success-800 text-white shadow-lip-success hover:bg-success-800 focus-visible:ring-success-700 active:shadow-[0_2px_0_var(--masar-lip-success)]',
      ghost:
        'bg-neutral-200 border-neutral-300 text-neutral-600 dark:bg-neutral-800 dark:border-neutral-700 dark:text-neutral-300 shadow-none hover:bg-neutral-300 dark:hover:bg-neutral-700',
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
