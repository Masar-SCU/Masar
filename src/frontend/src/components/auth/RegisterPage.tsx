import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { AlertCircle, CheckCircle2 } from 'lucide-react';
import { Input, Button } from '../ui';
import { api, ApiClientError } from '../../lib/api';
import { getCorrelationId, splitFieldErrors, validateNewPassword } from '../../lib/auth';
import type { RegisterResponse } from '../../types/api';
import { AuthShell } from './AuthShell';

const COLD_START_DELAY_MS = 2000;

export function RegisterPage() {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [academicYear, setAcademicYear] = useState(1);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [formError, setFormError] = useState('');
  const [correlationId, setCorrelationId] = useState<string | undefined>();
  const [submitting, setSubmitting] = useState(false);
  const [showColdStart, setShowColdStart] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [resendMessage, setResendMessage] = useState('');
  const [resendError, setResendError] = useState('');
  const [resending, setResending] = useState(false);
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
    const passwordError = validateNewPassword(password);
    if (passwordError) {
      nextErrors.password = passwordError;
    }
    if (academicYear < 1 || academicYear > 5) {
      nextErrors.academicyear = 'Select an academic year between 1 and 5.';
    }
    if (Object.keys(nextErrors).length > 0) {
      setFieldErrors(nextErrors);
      return;
    }

    setSubmitting(true);
    if (coldStartTimerRef.current !== null) window.clearTimeout(coldStartTimerRef.current);
    coldStartTimerRef.current = window.setTimeout(() => setShowColdStart(true), COLD_START_DELAY_MS);
    try {
      await api.post<RegisterResponse>('/api/auth/register', {
        email: email.trim(),
        password,
        academicYear,
      });
      setSubmitted(true);
    } catch (err) {
      const { fieldErrors: mapped, unmatchedMessages } = splitFieldErrors(err, [
        'email',
        'password',
        'academicyear',
      ]);
      setFieldErrors(mapped);
      if (unmatchedMessages.length > 0) {
        setFormError(unmatchedMessages.join(' '));
      } else if (Object.keys(mapped).length === 0) {
        setFormError(err instanceof Error ? err.message : 'Unable to create account.');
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

  const handleResend = async () => {
    setResending(true);
    setResendMessage('');
    setResendError('');
    try {
      await api.post('/api/auth/resend-verification', { email: email.trim() });
      setResendMessage('If an unverified account exists for this email, a new link was sent.');
    } catch (err) {
      setResendError(err instanceof Error ? err.message : 'Unable to resend verification email.');
    } finally {
      setResending(false);
    }
  };

  const footer = (
    <>
      Already have an account?{' '}
      <Link to="/login" className="font-semibold text-brand-700 hover:underline dark:text-brand-300">
        Sign in
      </Link>
    </>
  );

  if (submitted) {
    return (
      <AuthShell
        title="Check your email"
        subtitle="Confirm your student address to activate your account"
        footer={footer}
      >
        <div role="status" className="flex items-start gap-2.5 rounded-xl border border-success-300 bg-success-50 p-3.5 text-b3 text-success-900 dark:border-success-700 dark:bg-success-900/20 dark:text-success-300">
          <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
          <p className="text-start">
            If your registration can be completed, we sent a verification link to your email address.
          </p>
        </div>
        <Button type="button" variant="secondary" className="w-full" isLoading={resending} onClick={() => void handleResend()}>
          Resend verification email
        </Button>
        {resendMessage && <p role="status" className="text-center text-caption text-neutral-muted">{resendMessage}</p>}
        {resendError && (
          <p role="alert" className="flex items-center justify-center gap-1.5 text-center text-caption font-medium text-error-700 dark:text-error-400">
            <AlertCircle className="h-3.5 w-3.5 shrink-0" aria-hidden="true" />
            <span>{resendError}</span>
          </p>
        )}
      </AuthShell>
    );
  }

  return (
    <AuthShell
      title="Create your account"
      subtitle="Start building your personalized career path"
      showColdStart={showColdStart}
      footer={footer}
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
          autoComplete="new-password"
          dir="ltr"
          placeholder="At least 8 characters"
          helperText="8+ characters (max 72 English or 36 Arabic)."
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          error={fieldErrors.password}
          required
        />

        <div className="w-full space-y-1.5">
          <label htmlFor="register-academic-year" className="block text-label font-medium text-neutral-text">
            Academic Year
          </label>
          <select
            id="register-academic-year"
            name="academicYear"
            value={academicYear}
            disabled={submitting}
            onChange={(e) => setAcademicYear(Number(e.target.value))}
            aria-invalid={Boolean(fieldErrors.academicyear)}
            aria-describedby={fieldErrors.academicyear ? 'register-academic-year-error' : undefined}
            className={`w-full rounded-full border-2 bg-neutral-surface px-4 py-2.5 text-b2 text-neutral-text focus:outline-none focus:ring-2 disabled:cursor-not-allowed disabled:bg-neutral-100 disabled:text-neutral-400 dark:disabled:bg-neutral-800 ${
              fieldErrors.academicyear
                ? 'border-error-700 text-error-700 focus:border-error-700 focus:ring-error-700/30 dark:border-error-400 dark:text-error-400'
                : 'border-neutral-border focus:border-brand-700 focus:ring-brand-500/30 dark:focus:border-brand-400'
            }`}
          >
            {[1, 2, 3, 4, 5].map((year) => (
              <option key={year} value={year}>Year {year}</option>
            ))}
          </select>
          {fieldErrors.academicyear && (
            <p id="register-academic-year-error" role="alert" className="flex items-center gap-1 text-caption font-medium text-error-700 dark:text-error-400">
              <AlertCircle className="h-3.5 w-3.5 shrink-0" aria-hidden="true" />
              <span>{fieldErrors.academicyear}</span>
            </p>
          )}
        </div>

        <Button type="submit" variant="primary" className="w-full" isLoading={submitting}>
          Create Account
        </Button>
      </form>
    </AuthShell>
  );
}
