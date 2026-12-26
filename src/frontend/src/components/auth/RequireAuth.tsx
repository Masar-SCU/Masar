import { useEffect, useState } from 'react';
import { Link, Navigate, Outlet, useLocation } from 'react-router-dom';
import { AlertCircle } from 'lucide-react';
import { Button } from '../ui';
import { useAuthStore } from '../../stores/useAuthStore';
import { AuthShell } from './AuthShell';

const COLD_START_DELAY_MS = 2000;

export function RequireAuth() {
  const status = useAuthStore((s) => s.status);
  const preserveReturnPath = useAuthStore((s) => s.preserveReturnPath);
  const bootstrapError = useAuthStore((s) => s.bootstrapError);
  const bootstrapCorrelationId = useAuthStore((s) => s.bootstrapCorrelationId);
  const bootstrap = useAuthStore((s) => s.bootstrap);
  const location = useLocation();
  const [showColdStart, setShowColdStart] = useState(false);

  useEffect(() => {
    if (status !== 'checking') return;
    let active = true;
    const timer = window.setTimeout(() => setShowColdStart(true), COLD_START_DELAY_MS);
    void bootstrap().finally(() => {
      window.clearTimeout(timer);
      if (active) setShowColdStart(false);
    });
    return () => {
      active = false;
      window.clearTimeout(timer);
    };
  }, [status, bootstrap]);

  if (status === 'checking') {
    return (
      <AuthShell
        title="Checking your session"
        subtitle="Signing you back into Masar…"
        showColdStart={showColdStart}
      >
        <p role="status" aria-live="polite" className="text-center text-b2 text-neutral-muted">
          Please wait a moment.
        </p>
      </AuthShell>
    );
  }

  if (status === 'error') {
    return (
      <AuthShell
        title="Could not reach Masar"
        subtitle="The server did not respond. Please try again."
        footer={
          <Link to="/login" className="font-semibold text-brand-700 hover:underline dark:text-brand-300">
            Go to sign in
          </Link>
        }
      >
        <div
          role="alert"
          className="flex items-start gap-2 rounded-xl border border-error-300 bg-error-50 p-3 text-b3 text-error-800 dark:border-error-700 dark:bg-error-900/20 dark:text-error-300"
        >
          <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
          <div className="space-y-1 text-start">
            <p>{bootstrapError || 'Unable to verify your session.'}</p>
            {bootstrapCorrelationId && (
              <p className="font-mono text-[11px]" dir="ltr">
                Reference ID: {bootstrapCorrelationId}
              </p>
            )}
          </div>
        </div>
        <Button
          type="button"
          variant="primary"
          className="w-full"
          onClick={() => {
            setShowColdStart(false);
            void bootstrap();
          }}
        >
          Try again
        </Button>
      </AuthShell>
    );
  }

  if (status === 'unauthenticated') {
    return (
      <Navigate
        to="/login"
        state={preserveReturnPath ? { from: location } : null}
        replace
      />
    );
  }

  return <Outlet />;
}
