import { useEffect, useState } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuthStore } from '../../stores/useAuthStore';
import { AuthShell } from './AuthShell';

const COLD_START_DELAY_MS = 2000;

export function RequireAuth() {
  const status = useAuthStore((s) => s.status);
  const bootstrap = useAuthStore((s) => s.bootstrap);
  const location = useLocation();
  const [showColdStart, setShowColdStart] = useState(false);

  useEffect(() => {
    if (status !== 'checking') return;
    const timer = window.setTimeout(() => setShowColdStart(true), COLD_START_DELAY_MS);
    void bootstrap().finally(() => window.clearTimeout(timer));
    return () => window.clearTimeout(timer);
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

  if (status === 'unauthenticated') {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  return <Outlet />;
}
