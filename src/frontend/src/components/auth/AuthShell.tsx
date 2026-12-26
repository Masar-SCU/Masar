import type { PropsWithChildren, ReactNode } from 'react';
import { Card, ThemeToggle } from '../ui';
import { ColdStartBanner } from './ColdStartBanner';

interface AuthShellProps extends PropsWithChildren {
  title: string;
  subtitle: string;
  showColdStart?: boolean;
  footer?: ReactNode;
}

export function AuthShell({ title, subtitle, showColdStart = false, footer, children }: AuthShellProps) {
  return (
    <div className="min-h-screen bg-neutral-background px-4 py-8 text-neutral-text flex flex-col">
      <div className="mx-auto flex w-full max-w-md justify-end pb-4">
        <ThemeToggle />
      </div>

      <main className="mx-auto flex w-full max-w-md flex-1 items-center">
        <Card className="w-full rounded-2xl p-6 sm:p-8 space-y-5 shadow-sm hover:border-neutral-border">
          <div className="space-y-1.5 text-center">
            <div className="mx-auto mb-3 flex h-11 w-11 items-center justify-center rounded-xl bg-brand-600 text-xl font-bold text-white shadow-lip-brand">
              M
            </div>
            <h1 className="text-h2 font-bold text-neutral-text">{title}</h1>
            <p className="text-b2 text-neutral-muted">{subtitle}</p>
          </div>

          {showColdStart && <ColdStartBanner />}
          {children}
          {footer && <div className="pt-2 text-center text-b3 text-neutral-muted">{footer}</div>}
        </Card>
      </main>
    </div>
  );
}
