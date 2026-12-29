import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { AlertCircle } from 'lucide-react';
import { Input, Button } from '../ui';
import { api, ApiClientError } from '../../lib/api';
import { getCorrelationId, getSafeReturnPath, splitFieldErrors } from '../../lib/auth';
import { useAuthStore } from '../../stores/useAuthStore';
import type { AuthResponse } from '../../types/api';
import { AuthShell } from './AuthShell';

const COLD_START_DELAY_MS = 2000;

export function LoginPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const setSession = useAuthStore((s) => s.setSession);

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [formError, setFormError] = useState('');
  const [correlationId, setCorrelationId] = useState<string | undefined>();
  const [submitting, setSubmitting] = useState(false);
  const [showColdStart, setShowColdStart] = useState(false);
  const coldStartTimerRef = useRef<number | null>(null);

  useEffect(() => {
    return () => {
      if (coldStartTimerRef.current !== null) {
        window.clearTimeout(coldStartTimerRef.current);
      }
    };
  }, []);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setFieldErrors({});
    setFormError('');
    setCorrelationId(undefined);

    const nextErrors: Record<string, string> = {};
    if (!email.trim()) nextErrors.email = 'Email is required.';
    if (!password) nextErrors.password = 'Password is required.';
    if (Object.keys(nextErrors).length > 0) {
      setFieldErrors(nextErrors);
      return;
    }

    setSubmitting(true);
    if (coldStartTimerRef.current !== null) window.clearTimeout(coldStartTimerRef.current);
    coldStartTimerRef.current = window.setTimeout(() => setShowColdStart(true), COLD_START_DELAY_MS);
    try {
      const auth = await api.post<AuthResponse>('/api/auth/login', {
        email: email.trim(),
        password,
      });
      setSession(auth);
      const from = (location.state as { from?: unknown } | null)?.from;
      navigate(getSafeReturnPath(from), { replace: true });
    } catch (err) {
      const { fieldErrors: mapped, unmatchedMessages } = splitFieldErrors(err, ['email', 'password']);
      setFieldErrors(mapped);
      if (unmatchedMessages.length > 0) {
        setFormError(unmatchedMessages.join(' '));
      } else if (Object.keys(mapped).length === 0) {
        setFormError(err instanceof Error ? err.message : 'Unable to sign in.');
      }
      if (err instanceof ApiClientError && (err.status >= 500 || err.status === 0)) {
        setCorrelationId(getCorrelationId(err));
      }
    } finally {
      if (coldStartTimerRef.current !== null) {
        window.clearTimeout(coldStartTimerRef.current);
        coldStartTimerRef.current = null;
      }
      setShowColdStart(false);
      setSubmitting(false);
    }
  };

  return (
    <AuthShell
      title="Sign in to Masar"
      subtitle="Enter your university credentials to continue"
      showColdStart={showColdStart}
      footer={
        <>
          New to Masar?{' '}
          <Link to="/register" className="font-semibold text-brand-700 hover:underline dark:text-brand-300">
            Create an account
          </Link>
        </>
      }
    >
      <form className="space-y-4" onSubmit={(e) => void handleSubmit(e)} noValidate>
        {formError && (
          <div
            role="alert"
            className="flex items-start gap-2 rounded-xl border border-error-300 bg-error-50 p-3 text-b3 text-error-800 dark:border-error-700 dark:bg-error-900/20 dark:text-error-300"
          >
            <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
            <div className="space-y-1 text-start">
              <p>{formError}</p>
              {correlationId && (
                <p className="font-mono text-[11px] opacity-80" dir="ltr">
                  Reference ID: {correlationId}
                </p>
              )}
            </div>
          </div>
        )}

        <Input
          label="University Email"
          type="email"
          name="email"
          autoComplete="email"
          dir="ltr"
          placeholder="student@suez.edu.eg"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          error={fieldErrors.email}
          required
        />

        <Input
          label="Password"
          type="password"
          name="password"
          autoComplete="current-password"
          dir="ltr"
          placeholder="••••••••"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          error={fieldErrors.password}
          required
        />

        <Button type="submit" variant="primary" className="w-full" isLoading={submitting}>
          Sign In
        </Button>
      </form>
    </AuthShell>
  );
}
