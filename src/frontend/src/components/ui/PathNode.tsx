import * as React from 'react';
import {
  Check,
  CheckCheck,
  Play,
  Circle,
  AlertTriangle,
  Lock,
  BookOpen,
  Zap,
  ShieldCheck,
  Trophy,
  type LucideIcon,
} from 'lucide-react';
import { cn } from '../../lib/utils';
import type { AtomDisplayState, CheckpointState } from '../../types/api';

interface NodeMeta {
  label: string;
  icon: LucideIcon;
  surface: string;
  border: string;
  ink: string;
  focus: string;
  borderStyle: string;
  glow: string;
}

/**
 * Per-state visual metadata for the 6 atomic path node display states.
 * State is conveyed by icon + border style + surface + ink + ARIA label,
 * never by color alone (WCAG 2.1 SC 1.4.1).
 */
const NODE_META: Record<AtomDisplayState, NodeMeta> = {
  learned: {
    label: 'Learned',
    icon: Check,
    surface: 'bg-node-learned-surface',
    border: 'border-node-learned-border',
    ink: 'text-node-learned-ink',
    focus: 'focus-visible:ring-node-learned-border',
    borderStyle: 'border-solid',
    glow: '',
  },
  assumed: {
    label: 'Assumed',
    icon: CheckCheck,
    surface: 'bg-node-assumed-surface',
    border: 'border-node-assumed-border',
    ink: 'text-node-assumed-ink',
    focus: 'focus-visible:ring-node-assumed-border',
    borderStyle: 'border-dotted',
    glow: '',
  },
  current: {
    label: 'Current',
    icon: Play,
    surface: 'bg-node-current-surface',
    border: 'border-node-current-border',
    ink: 'text-node-current-ink',
    focus: 'focus-visible:ring-node-current-border',
    borderStyle: 'border-solid',
    glow: 'ring-2 ring-node-current-border/40 motion-reduce:ring-0 motion-reduce:animate-none animate-pulse',
  },
  available: {
    label: 'Available',
    icon: Circle,
    surface: 'bg-node-available-surface',
    border: 'border-node-available-border',
    ink: 'text-node-available-ink',
    focus: 'focus-visible:ring-node-available-border',
    borderStyle: 'border-solid',
    glow: '',
  },
  shaky: {
    label: 'Needs review',
    icon: AlertTriangle,
    surface: 'bg-node-shaky-surface',
    border: 'border-node-shaky-border',
    ink: 'text-node-shaky-ink',
    focus: 'focus-visible:ring-node-shaky-border',
    borderStyle: 'border-solid',
    glow: '',
  },
  locked: {
    label: 'Locked',
    icon: Lock,
    surface: 'bg-node-locked-surface',
    border: 'border-node-locked-border',
    ink: 'text-node-locked-ink',
    focus: 'focus-visible:ring-node-locked-border',
    borderStyle: 'border-dashed',
    glow: '',
  },
};

function buildAriaLabel(state: AtomDisplayState, title: string, prerequisites: string[]): string {
  switch (state) {
    case 'learned':
      return `Completed atom: ${title}. Mastery confirmed.`;
    case 'assumed':
      return `Assumed known via placement: ${title}.`;
    case 'current':
      return `Current atom: ${title}. Ready to start.`;
    case 'available':
      return `Available atom: ${title}.`;
    case 'shaky':
      return `Needs review: ${title}. Failed in recent session.`;
    case 'locked':
      return `Locked atom: ${title}. Requires ${prerequisites.join(', ') || 'prerequisites'}.`;
    default:
      return title;
  }
}

export interface PathNodeProps extends React.ButtonHTMLAttributes<HTMLButtonElement> {
  /** Derived display state driving icon, border and ARIA label. */
  state: AtomDisplayState;
  /** Atom title used in the accessible label. */
  title: string;
  /** Prerequisite titles surfaced in the locked ARIA label. */
  prerequisites?: string[];
  /** Optional visible caption rendered beside the node. */
  caption?: string;
}

/**
 * A single interactive node in the winding learning path.
 * Keyboard accessible (native button: Enter/Space) with a non-color state indicator.
 */
export const PathNode = React.forwardRef<HTMLButtonElement, PathNodeProps>(
  ({ state, title, prerequisites = [], caption, className, ...props }, ref) => {
    const meta = NODE_META[state];
    const Icon = meta.icon;
    const ariaLabel = buildAriaLabel(state, title, prerequisites);

    return (
      <button
        ref={ref}
        type="button"
        aria-label={ariaLabel}
        className={cn(
          'group inline-flex items-center gap-3 rounded-lg ps-2 pe-3 py-1.5 text-start transition-colors',
          'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-offset-2 motion-reduce:transition-none',
          meta.focus,
          className
        )}
        {...props}
      >
        <span
          aria-hidden="true"
          className={cn(
            'flex h-9 w-9 shrink-0 items-center justify-center rounded-full border-2',
            meta.surface,
            meta.border,
            meta.ink,
            meta.borderStyle,
            meta.glow
          )}
        >
          <Icon className="h-4 w-4" aria-hidden="true" />
        </span>
        <span className="flex flex-col">
          <span className="text-b2 font-semibold text-neutral-900">{title}</span>
          <span className={cn('text-caption font-medium', meta.ink)}>{meta.label}</span>
          {caption ? <span className="text-caption text-neutral-500">{caption}</span> : null}
        </span>
      </button>
    );
  }
);
PathNode.displayName = 'PathNode';

export interface UnitBannerProps extends React.HTMLAttributes<HTMLDivElement> {
  title: string;
  description?: string;
  atomsDone: number;
  atomsTotal: number;
  canTestOut?: boolean;
  onGuidebook?: () => void;
  onTestOut?: () => void;
}

/**
 * Responsive unit milestone header separating curriculum units.
 * Includes guidebook trigger and test-out CTA with logical (RTL-safe) spacing.
 */
export const UnitBanner = React.forwardRef<HTMLDivElement, UnitBannerProps>(
  (
    { title, description, atomsDone, atomsTotal, canTestOut = true, onGuidebook, onTestOut, className, ...props },
    ref
  ) => {
    return (
      <div
        ref={ref}
        className={cn(
          'rounded-lg border border-neutral-border bg-neutral-surface p-4 shadow-sm',
          className
        )}
        {...props}
      >
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="min-w-0">
            <h3 className="text-h4 font-semibold text-neutral-900">{title}</h3>
            {description ? <p className="text-b2 text-neutral-600 mt-0.5">{description}</p> : null}
          </div>
          <div className="flex items-center gap-2">
            <button
              type="button"
              onClick={onGuidebook}
              className="inline-flex items-center gap-1.5 rounded-lg border border-neutral-300 bg-neutral-surface px-3 py-1.5 text-small font-semibold text-neutral-700 transition-colors hover:bg-neutral-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 focus-visible:ring-offset-2 motion-reduce:transition-none"
            >
              <BookOpen className="h-4 w-4 text-accent-600" aria-hidden="true" />
              <span>Guidebook</span>
            </button>
            <button
              type="button"
              onClick={onTestOut}
              disabled={!canTestOut}
              className="inline-flex items-center gap-1.5 rounded-lg bg-brand-700 px-3 py-1.5 text-small font-semibold text-white transition-colors hover:bg-brand-800 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 focus-visible:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-50 motion-reduce:transition-none"
            >
              <Zap className="h-4 w-4" aria-hidden="true" />
              <span>Test Out</span>
            </button>
          </div>
        </div>
        <p className="mt-2 text-caption font-medium text-neutral-500">
          Progress: {atomsDone}/{atomsTotal} atoms
        </p>
      </div>
    );
  }
);
UnitBanner.displayName = 'UnitBanner';

const CHECKPOINT_META: Record<CheckpointState, { label: string; icon: LucideIcon; ink: string; surface: string }> = {
  locked: { label: 'Locked', icon: Lock, ink: 'text-node-locked-ink', surface: 'bg-node-locked-surface' },
  available: { label: 'Available', icon: ShieldCheck, ink: 'text-node-available-ink', surface: 'bg-node-available-surface' },
  passed: { label: 'Passed', icon: Check, ink: 'text-node-learned-ink', surface: 'bg-node-learned-surface' },
};

export interface UnitCheckpointProps extends React.ButtonHTMLAttributes<HTMLButtonElement> {
  state: CheckpointState;
  title: string;
}

/**
 * Hexagonal shield node at the terminus of a unit. Non-color state indicator + ARIA label.
 */
export const UnitCheckpoint = React.forwardRef<HTMLButtonElement, UnitCheckpointProps>(
  ({ state, title, className, ...props }, ref) => {
    const meta = CHECKPOINT_META[state];
    const Icon = meta.icon;
    return (
      <button
        ref={ref}
        type="button"
        aria-label={`Unit checkpoint: ${title}. ${meta.label}.`}
        className={cn(
          'inline-flex flex-col items-center gap-1 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 focus-visible:ring-offset-2 motion-reduce:transition-none',
          className
        )}
        {...props}
      >
        <span
          aria-hidden="true"
          className={cn(
            'flex h-14 w-14 items-center justify-center',
            meta.surface,
            meta.ink
          )}
          style={{ clipPath: 'polygon(50% 0%, 93% 25%, 93% 75%, 50% 100%, 7% 75%, 7% 25%)' }}
        >
          <Icon className="h-6 w-6" aria-hidden="true" />
        </span>
        <span className="text-caption font-semibold text-neutral-700">{meta.label}</span>
      </button>
    );
  }
);
UnitCheckpoint.displayName = 'UnitCheckpoint';

export type CapstoneStatus = 'available' | 'in_progress' | 'submitted';

const CAPSTONE_META: Record<CapstoneStatus, { label: string; icon: LucideIcon; ink: string; surface: string }> = {
  available: { label: 'Available', icon: Trophy, ink: 'text-node-available-ink', surface: 'bg-node-available-surface' },
  in_progress: { label: 'In progress', icon: Trophy, ink: 'text-node-current-ink', surface: 'bg-node-current-surface' },
  submitted: { label: 'Submitted', icon: Check, ink: 'text-node-learned-ink', surface: 'bg-node-learned-surface' },
};

export interface StageCapstoneProps extends React.ButtonHTMLAttributes<HTMLButtonElement> {
  status: CapstoneStatus;
  title: string;
}

/**
 * Diamond-shaped milestone node at the terminus of a stage. Non-color state indicator + ARIA label.
 */
export const StageCapstone = React.forwardRef<HTMLButtonElement, StageCapstoneProps>(
  ({ status, title, className, ...props }, ref) => {
    const meta = CAPSTONE_META[status];
    const Icon = meta.icon;
    return (
      <button
        ref={ref}
        type="button"
        aria-label={`Stage capstone project: ${title}. ${meta.label}.`}
        className={cn(
          'inline-flex flex-col items-center gap-1 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 focus-visible:ring-offset-2 motion-reduce:transition-none',
          className
        )}
        {...props}
      >
        <span
          aria-hidden="true"
          className={cn('flex h-14 w-14 rotate-45 items-center justify-center rounded-md border-2 border-current', meta.surface, meta.ink)}
        >
          <Icon className="h-6 w-6 -rotate-45" aria-hidden="true" />
        </span>
        <span className="text-caption font-semibold text-neutral-700">{meta.label}</span>
      </button>
    );
  }
);
StageCapstone.displayName = 'StageCapstone';