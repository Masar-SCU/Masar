import * as React from 'react';
import { BookOpen } from 'lucide-react';
import { cn } from '../../lib/utils';

export interface UnitBannerProps {
  eyebrow: string;
  title: string;
  onGuidebook?: () => void;
  guidebookLabel?: string;
  className?: string;
}

export const UnitBanner: React.FC<UnitBannerProps> = ({
  eyebrow,
  title,
  onGuidebook,
  guidebookLabel = 'Guidebook',
  className,
}) => {
  return (
    <div
      className={cn(
        'flex w-full items-center justify-between gap-4 rounded-xl bg-[var(--masar-bg-banner)] px-6 py-5 text-white shadow-lip-brand',
        className
      )}
    >
      <div className="min-w-0 space-y-0.5 text-start">
        <p className="text-caption font-bold uppercase tracking-wide text-brand-100">
          {eyebrow}
        </p>
        <h2 className="truncate text-h3 font-extrabold text-white">{title}</h2>
      </div>

      {onGuidebook && (
        <button
          type="button"
          onClick={onGuidebook}
          className="inline-flex shrink-0 items-center gap-2 rounded-lg border-2 border-brand-200 bg-brand-700 px-4 py-2.5 text-small font-bold uppercase tracking-wide text-white shadow-[0_3px_0_var(--masar-lip-brand)] transition-all active:shadow-[0_1px_0_var(--masar-lip-brand)] dark:border-brand-500 dark:bg-neutral-900 dark:text-brand-200 dark:shadow-[0_3px_0_#0F766E] dark:active:shadow-[0_1px_0_#0F766E] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-white focus-visible:ring-offset-2 focus-visible:ring-offset-brand-700 motion-safe:active:translate-y-[2px] motion-reduce:transition-none motion-reduce:transform-none"
        >
          <BookOpen className="h-4 w-4" aria-hidden="true" />
          <span>{guidebookLabel}</span>
        </button>
      )}
    </div>
  );
};
