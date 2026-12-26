import { cn } from '../../lib/utils';

export interface BrandProps {
  className?: string;
  markClassName?: string;
  wordmarkClassName?: string;
}

export function Brand({ className, markClassName, wordmarkClassName }: BrandProps) {
  return (
    <span className={cn('inline-flex items-center gap-3', className)}>
      <img
        src="/favicon.svg"
        alt=""
        aria-hidden="true"
        className={cn('h-6 w-6 shrink-0', markClassName)}
      />
      <span
        className={cn(
          'text-[24px] font-black leading-none text-brand-700 dark:text-brand-400',
          wordmarkClassName
        )}
      >
        masar
      </span>
    </span>
  );
}
