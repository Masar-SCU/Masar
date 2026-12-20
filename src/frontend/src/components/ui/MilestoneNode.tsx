import * as React from 'react';
import { Trophy, Star } from 'lucide-react';
import { cn } from '../../lib/utils';

export interface MilestoneNodeProps extends React.ButtonHTMLAttributes<HTMLButtonElement> {
  kind: 'checkpoint' | 'capstone';
  label?: string;
}

export const MilestoneNode = React.forwardRef<HTMLButtonElement, MilestoneNodeProps>(
  ({ kind, label, className, ...props }, ref) => {
    const isCheckpoint = kind === 'checkpoint';
    const defaultLabel = isCheckpoint ? 'Checkpoint (+50 XP)' : 'Capstone (+100 XP)';
    const aria = label || defaultLabel;

    return (
      <button
        ref={ref}
        type="button"
        aria-label={aria}
        className={cn(
          'group inline-flex flex-col items-center gap-1.5 rounded-xl p-1 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 focus-visible:ring-offset-2 dark:focus-visible:ring-offset-neutral-900',
          'motion-safe:active:translate-y-[2px] motion-reduce:transition-none motion-reduce:transform-none',
          className
        )}
        {...props}
      >
        <span className="relative inline-flex h-[74px] w-[74px] items-center justify-center">
          {/* Inline SVG polygon so border strokes stay crisp (clip-path crops strokes) */}
          <svg
            width="74"
            height="74"
            viewBox="0 0 74 74"
            aria-hidden="true"
            className="h-full w-full"
          >
            {isCheckpoint ? (
              <>
                <polygon
                  points="37,6 64,21 64,51 37,66 10,51 10,21"
                  fill="#1E40AF"
                  stroke="#1E3A8A"
                  strokeWidth="3"
                  strokeLinejoin="round"
                  transform="translate(0,4)"
                />
                <polygon
                  points="37,6 64,21 64,51 37,66 10,51 10,21"
                  fill="#2563EB"
                  stroke="#1E40AF"
                  strokeWidth="3"
                  strokeLinejoin="round"
                />
              </>
            ) : (
              <>
                <polygon
                  points="37,6 67,36 37,66 7,36"
                  fill="#B45309"
                  stroke="#92400E"
                  strokeWidth="3"
                  strokeLinejoin="round"
                  transform="translate(0,4)"
                />
                <polygon
                  points="37,6 67,36 37,66 7,36"
                  fill="#D97706"
                  stroke="#B45309"
                  strokeWidth="3"
                  strokeLinejoin="round"
                />
              </>
            )}
          </svg>
          <span className="pointer-events-none absolute inset-0 flex items-center justify-center text-white">
            {isCheckpoint ? (
              <Trophy className="h-6 w-6 stroke-[2.2]" aria-hidden="true" />
            ) : (
              <Star className="h-6 w-6 fill-white stroke-[2]" aria-hidden="true" />
            )}
          </span>
        </span>
        <span
          className={cn(
            'text-caption font-bold',
            isCheckpoint ? 'text-accent-800 dark:text-accent-400' : 'text-warning-800 dark:text-warning-400'
          )}
        >
          {aria}
        </span>
      </button>
    );
  }
);

MilestoneNode.displayName = 'MilestoneNode';
