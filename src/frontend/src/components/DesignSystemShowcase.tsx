import * as React from 'react';
import {
  Button,
  Input,
  Textarea,
  Badge,
  Card,
  CardHeader,
  CardTitle,
  CardDescription,
  CardContent,
  CardFooter,
  ConfirmationModal,
  PathNode,
  MilestoneNode,
  UnitBanner,
  ProgressBar,
  TactileTile,
  ThemeToggle,
  Mascot,
  type MascotPose,
} from './ui';
import type { AtomDisplayState } from '../types/api';
import { ArrowRight, Sparkles, Trash2 } from 'lucide-react';

const NODE_STATES: AtomDisplayState[] = [
  'learned',
  'assumed',
  'current',
  'available',
  'shaky',
  'locked',
];

const MASCOT_POSES: MascotPose[] = [
  'normal',
  'celebration',
  'empty-state',
  'encouragement',
  'cold-start-loading',
];

export function DesignSystemShowcase() {
  const [modalOpen, setModalOpen] = React.useState(false);
  const [deleteModalOpen, setDeleteModalOpen] = React.useState(false);

  return (
    <div className="mx-auto max-w-5xl space-y-10 pb-12">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="text-h1 font-bold text-neutral-text">Masar Design System</h1>
          <p className="mt-1 text-b1 text-neutral-muted">
            Dev-only preview of Light/Dark tokens, tactile 3D UI, PathNodes, and OD-3 mascot SVGs.
          </p>
        </div>
        <ThemeToggle />
      </div>

      <section className="space-y-4">
        <h2 className="border-b border-neutral-border pb-2 text-h2 font-semibold text-neutral-text">
          1. Tactile Buttons
        </h2>
        <div className="flex flex-wrap items-center gap-4">
          <Button variant="primary">Start Lesson</Button>
          <Button variant="secondary">Review Now</Button>
          <Button variant="outline">I Already Have an Account</Button>
          <Button variant="success">Continue</Button>
          <Button variant="destructive">Delete Account</Button>
          <Button variant="ghost">Skip</Button>
          <Button variant="primary" isLoading>
            Saving
          </Button>
          <Button variant="primary" disabled>
            Check
          </Button>
          <Button variant="primary" rightIcon={<ArrowRight className="h-4 w-4" />}>
            Next
          </Button>
          <Button variant="outline" leftIcon={<Sparkles className="h-4 w-4 text-brand-600 dark:text-brand-400" />}>
            AI Match
          </Button>
        </div>
      </section>

      <section className="space-y-6">
        <h2 className="border-b border-neutral-border pb-2 text-h2 font-semibold text-neutral-text">
          2. Atomic Path Nodes, Unit Banner &amp; Milestones
        </h2>
        <UnitBanner
          eyebrow="Section 1, Unit 1 · 4/8 Atoms"
          title="Relational Modeling & SQL Basics"
          onGuidebook={() => setModalOpen(true)}
        />
        <div className="flex flex-wrap items-end gap-8 rounded-2xl border-2 border-neutral-border bg-neutral-surface p-6">
          {NODE_STATES.map((state) => (
            <PathNode
              key={state}
              state={state}
              title={`SQL ${state} example`}
              prerequisites={state === 'locked' ? ['Primary Keys'] : undefined}
            />
          ))}
        </div>
        <div className="flex flex-wrap items-center gap-8">
          <MilestoneNode kind="checkpoint" />
          <MilestoneNode kind="capstone" />
        </div>
        <div className="max-w-lg space-y-3">
          <ProgressBar value={65} tone="brand" label="Weekly study goal progress" />
          <ProgressBar value={72} tone="warning" label="Lesson player progress" />
          <ProgressBar value={100} tone="success" label="Completed unit progress" />
        </div>
      </section>

      <section className="space-y-4">
        <h2 className="border-b border-neutral-border pb-2 text-h2 font-semibold text-neutral-text">
          3. Severity Badges &amp; Lesson Tactile Tiles
        </h2>
        <div className="flex flex-wrap items-center gap-3">
          <Badge variant="critical">Critical Gap</Badge>
          <Badge variant="moderate">Moderate Gap</Badge>
          <Badge variant="minor">Minor Gap</Badge>
          <Badge variant="met">Met</Badge>
          <Badge variant="strength">Strength</Badge>
          <Badge variant="brand">.NET Track</Badge>
          <Badge variant="neutral">Tag</Badge>
        </div>
        <div className="flex flex-wrap items-center gap-3">
          <TactileTile state="default">FOREIGN KEY</TactileTile>
          <TactileTile state="selected">PRIMARY KEY</TactileTile>
          <TactileTile state="correct">REFERENCES</TactileTile>
          <TactileTile state="incorrect">UNIQUE KEY</TactileTile>
        </div>
      </section>

      <section className="space-y-4">
        <h2 className="border-b border-neutral-border pb-2 text-h2 font-semibold text-neutral-text">
          4. OD-3 Original Mascot (5 Snapped SVGs)
        </h2>
        <div className="flex flex-wrap gap-4">
          {MASCOT_POSES.map((pose) => (
            <div
              key={pose}
              className="flex flex-col items-center gap-2 rounded-2xl border-2 border-neutral-border bg-neutral-surface p-4"
            >
              <Mascot pose={pose} size={96} />
              <span className="font-mono text-caption text-neutral-muted">{pose}</span>
            </div>
          ))}
        </div>
      </section>

      <section className="space-y-4">
        <h2 className="border-b border-neutral-border pb-2 text-h2 font-semibold text-neutral-text">
          5. Form Inputs, Cards &amp; Modals
        </h2>
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
          <Input
            type="search"
            label="Search Skills or Aliases"
            placeholder="e.g. Postgres, Docker, React..."
          />
          <Input
            type="password"
            label="Password"
            placeholder="Enter password"
            helperText="Logical icon slots work in both LTR and RTL."
          />
          <Textarea
            label="Career Goal"
            placeholder="Describe your target role..."
            helperText="Max 500 characters."
          />
          <Card isSelected selectedLabel="Your target">
            <CardHeader>
              <CardTitle>Backend Development (.NET)</CardTitle>
              <CardDescription>Readiness 64.60% (+1.76% over 7 days).</CardDescription>
            </CardHeader>
            <CardContent className="flex items-center gap-3">
              <Button variant="primary" size="sm" onClick={() => setModalOpen(true)}>
                Open Modal
              </Button>
              <Button
                variant="destructive"
                size="sm"
                leftIcon={<Trash2 className="h-4 w-4" />}
                onClick={() => setDeleteModalOpen(true)}
              >
                Delete
              </Button>
            </CardContent>
            <CardFooter>
              <Badge variant="brand">6 units remaining</Badge>
            </CardFooter>
          </Card>
        </div>

        <ConfirmationModal
          isOpen={modalOpen}
          onClose={() => setModalOpen(false)}
          onConfirm={() => setModalOpen(false)}
          title="Unit Guidebook"
          description="Summary of keys, constraints, and joins for Relational Modeling."
          confirmText="Got It"
        />

        <ConfirmationModal
          isOpen={deleteModalOpen}
          onClose={() => setDeleteModalOpen(false)}
          onConfirm={() => setDeleteModalOpen(false)}
          variant="destructive"
          title="Delete Your Account?"
          description="Your profile, skills, and path progress will be permanently removed."
          confirmText="Delete Account"
        />
      </section>
    </div>
  );
}
