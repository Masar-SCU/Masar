import * as React from 'react';
import { Check, CheckCheck, Play, Circle, AlertCircle, Lock } from 'lucide-react';
import type { AtomDisplayState } from '../../types/api';
import { cn } from '../../lib/utils';

export interface PathNodeProps extends Omit<React.ButtonHTMLAttributes<HTMLButtonElement>, 'disabled'> {
  state: AtomDisplayState;
  title: string;
  prerequisites?: string[];
  showStartBubble?: boolean;
}

const stateConfig: Record<
  AtomDisplayState,
  {
    icon: React.ComponentType<{ className?: string; 'aria-hidden'?: boolean | 'true' | 'false' }>;
    borderStyle: string;
    lip: string;
    bgVar: string;
    borderVar: string;
    inkVar: string;
    ariaText: (title: string, prerequisites?: string[]) => string;
  }
> = {
  learned: {
    icon: Check,
    borderStyle: 'border-solid',
    lip: 'shadow-[0_6px_0_var(--masar-lip-brand)]',
    bgVar: 'var(--masar-node-learned-bg)',
    borderVar: 'var(--masar-node-learned-border)',
    inkVar: 'var(--masar-node-learned-ink)',
    ariaText: (t) => `Completed atom: ${t}. Mastery confirmed.`,
  },
  assumed: {
    icon: CheckCheck,
    borderStyle: 'border-dotted',
    lip: 'shadow-[0_6px_0_var(--masar-brand-fill)]',
    bgVar: 'var(--masar-node-assumed-bg)',
    borderVar: 'var(--masar-node-assumed-border)',
    inkVar: 'var(--masar-node-assumed-ink)',
    ariaText: (t) => `Assumed known via placement: ${t}.`,
  },
  current: {
    icon: Play,
    borderStyle: 'border-solid',
    lip: 'shadow-[0_6px_0_var(--masar-lip-brand)]',
    bgVar: 'var(--masar-node-current-bg)',
    borderVar: 'var(--masar-node-current-border)',
    inkVar: '#FFFFFF',
    ariaText: (t) => `Current atom: ${t}. Ready to start.`,
  },
  available: {
    icon: Circle,
    borderStyle: 'border-solid',
    lip: 'shadow-[0_6px_0_var(--masar-lip-neutral)]',
    bgVar: 'var(--masar-node-available-bg)',
    borderVar: 'var(--masar-node-available-border)',
    inkVar: 'var(--masar-node-available-ink)',
    ariaText: (t) => `Available atom: ${t}.`,
  },
  shaky: {
    icon: AlertCircle,
    borderStyle: 'border-solid',
    lip: 'shadow-[0_6px_0_#B45309]',
    bgVar: 'var(--masar-node-shaky-bg)',
    borderVar: 'var(--masar-node-shaky-border)',
    inkVar: 'var(--masar-node-shaky-ink)',
    ariaText: (t) => `Needs review: ${t}.`,
  },
  locked: {
    icon: Lock,
    borderStyle: 'border-dashed',
    lip: 'shadow-[0_6px_0_var(--masar-lip-neutral)]',
    bgVar: 'var(--masar-node-locked-bg)',
    borderVar: 'var(--masar-node-locked-border)',
    inkVar: 'var(--masar-node-locked-ink)',
    ariaText: (t, pre) =>
      pre && pre.length > 0
        ? `Locked atom: ${t}. Requires ${pre.join(', ')}.`
        : `Locked atom: ${t}. Complete prerequisites first.`,
  },
};

export const PathNode = React.forwardRef<HTMLButtonElement, PathNodeProps>(
  ({ state, title, prerequisites, showStartBubble = state === 'current', className, ...props }, ref) => {
    const cfg = stateConfig[state];
    const Icon = cfg.icon;
    const isLocked = state === 'locked';

    return (
      <div className="relative inline-flex flex-col items-center gap-2">
        {showStartBubble && state === 'current' && (
          <span
            aria-hidden="true"
            className="mb-1 rounded-xl border-2 border-[var(--masar-border-strong)] bg-neutral-surface px-4 py-1.5 text-small font-black uppercase tracking-wider text-[var(--masar-text-brand)] shadow-bubble motion-safe:animate-bounce motion-reduce:animate-none"
          >
            Start
          </span>
        )}
        <div
          className={cn(
            'inline-flex items-center justify-center rounded-full p-1.5',
            state === 'current' && 'border-4 border-[var(--masar-node-current-ring)]'
          )}
        >
          <button
            ref={ref}
            type="button"
            aria-label={cfg.ariaText(title, prerequisites)}
            aria-disabled={isLocked ? 'true' : undefined}
            title={isLocked && prerequisites?.length ? `Requires: ${prerequisites.join(', ')}` : title}
            className={cn(
              'inline-flex h-[62px] w-[62px] items-center justify-center rounded-full border-[2.5px] transition-transform',
              'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 focus-visible:ring-offset-2 dark:focus-visible:ring-offset-neutral-900',
              'motion-safe:active:translate-y-[2px] motion-reduce:transition-none motion-reduce:transform-none',
              isLocked ? 'cursor-help' : 'cursor-pointer',
              cfg.borderStyle,
              cfg.lip,
              className
            )}
            style={{
              backgroundColor: cfg.bgVar,
              borderColor: cfg.borderVar,
              color: cfg.inkVar,
            }}
            {...props}
          >
            <Icon className="h-6 w-6 stroke-[2.5]" aria-hidden="true" />
          </button>
        </div>
        <span className="font-mono text-caption font-semibold text-neutral-muted">{state}</span>
      </div>
    );
  }
);

PathNode.displayName = 'PathNode';
