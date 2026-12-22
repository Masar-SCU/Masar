import * as React from 'react';
import { cn } from '../../lib/utils';

export interface ProgressBarProps {
  value: number;
  max?: number;
  tone?: 'brand' | 'warning' | 'success';
  label: string;
  className?: string;
}

const toneClasses = {
  brand: 'bg-brand-600',
  warning: 'bg-warning-600',
  success: 'bg-success-700',
};

export const ProgressBar: React.FC<ProgressBarProps> = ({
  value,
  max = 100,
  tone = 'brand',
  label,
  className,
}) => {
  const safeMax = max > 0 ? max : 100;
  const clampedValue = Math.max(0, Math.min(safeMax, value));
  const pct = (clampedValue / safeMax) * 100;

  return (
    <div
      role="progressbar"
      aria-label={label}
      aria-valuemin={0}
      aria-valuemax={safeMax}
      aria-valuenow={Math.round(clampedValue)}
      className={cn(
        'relative h-[18px] w-full overflow-hidden rounded-full bg-neutral-200 dark:bg-neutral-800',
        className
      )}
    >
      <div
        className={cn(
          'relative h-full rounded-full transition-[width] duration-300 motion-reduce:transition-none',
          toneClasses[tone]
        )}
        style={{ width: `${pct}%` }}
      >
        {pct > 4 && (
          <span
            aria-hidden="true"
            className="absolute inset-x-3 top-[3px] h-[5px] rounded-full bg-white/35"
          />
        )}
      </div>
    </div>
  );
};
