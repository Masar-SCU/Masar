import { AUTH_TOKEN_KEY, LEGACY_AUTH_TOKEN_KEY } from './constants.ts';

export const MAX_NEW_PASSWORD_BYTES = 72;
const utf8Encoder = new TextEncoder();

export function validateNewPassword(password: string): string | null {
  if (password.length < 8) {
    return 'Password must be at least 8 characters.';
  }
  if (utf8Encoder.encode(password).length > MAX_NEW_PASSWORD_BYTES) {
    return 'Password is too long. Use at most 72 English characters or 36 Arabic characters.';
  }
  return null;
}

export function isAuthEndpoint(url?: string): boolean {
  if (!url) return false;
  try {
    const pathname = new URL(url, 'http://localhost').pathname.toLowerCase();
    // Wrong current password returns 400 on the backend, so 401 means an expired token.
    if (pathname === '/api/auth/password') return false;
    return pathname === '/api/auth' || pathname.startsWith('/api/auth/');
  } catch {
    return false;
  }
}

export function getFieldErrors(error: unknown): Record<string, string> {
  if (!error || typeof error !== 'object' || !('details' in error)) return {};
  const details = (error as { details?: Array<{ field?: string; message?: string }> }).details;
  if (!Array.isArray(details)) return {};

  const fieldErrors: Record<string, string> = {};
  for (const item of details) {
    if (typeof item?.field === 'string' && typeof item?.message === 'string') {
      const key = item.field.trim().toLowerCase();
      if (key && !(key in fieldErrors)) fieldErrors[key] = item.message;
    }
  }
  return fieldErrors;
}

export function getCorrelationId(error: unknown): string | undefined {
  if (!error || typeof error !== 'object' || !('correlationId' in error)) return undefined;
  const value = (error as { correlationId?: unknown }).correlationId;
  return typeof value === 'string' && value.trim().length > 0 ? value.trim() : undefined;
}

export function splitFieldErrors(
  error: unknown,
  knownFields: readonly string[]
): { fieldErrors: Record<string, string>; unmatchedMessages: string[] } {
  const allowed = new Set(knownFields.map((field) => field.toLowerCase()));
  const fieldErrors: Record<string, string> = {};
  const unmatchedMessages: string[] = [];

  for (const [key, message] of Object.entries(getFieldErrors(error))) {
    if (allowed.has(key)) {
      fieldErrors[key] = message;
    } else {
      unmatchedMessages.push(message);
    }
  }

  return { fieldErrors, unmatchedMessages };
}

function hasControlChars(value: string): boolean {
  for (let i = 0; i < value.length; i += 1) {
    const code = value.charCodeAt(i);
    if (code <= 0x1f || code === 0x7f) return true;
  }
  return false;
}

export function getSafeReturnPath(from: unknown, fallback = '/path'): string {
  let candidate = '';
  if (typeof from === 'string') {
    candidate = from;
  } else if (from && typeof from === 'object' && 'pathname' in from) {
    const loc = from as { pathname?: unknown; search?: unknown; hash?: unknown };
    const pathname = typeof loc.pathname === 'string' ? loc.pathname : '';
    const search = typeof loc.search === 'string' ? loc.search : '';
    const hash = typeof loc.hash === 'string' ? loc.hash : '';
    candidate = `${pathname}${search}${hash}`;
  }

  if (
    !candidate.startsWith('/') ||
    candidate.startsWith('//') ||
    candidate.includes('\\') ||
    hasControlChars(candidate)
  ) {
    return fallback;
  }

  try {
    const parsed = new URL(candidate, 'https://masar.local');
    if (parsed.origin !== 'https://masar.local') return fallback;
    const normalizedPath = parsed.pathname.toLowerCase().replace(/\/+$/, '') || '/';
    if (normalizedPath === '/' || normalizedPath === '/login' || normalizedPath === '/register') {
      return fallback;
    }
  } catch {
    return fallback;
  }

  return candidate;
}

export function clearLegacyAuthStorage(): void {
  try {
    if (typeof localStorage !== 'undefined') {
      localStorage.removeItem(AUTH_TOKEN_KEY);
      localStorage.removeItem(LEGACY_AUTH_TOKEN_KEY);
    }
  } catch {
    // Ignore storage access errors in restricted browsing contexts.
  }
}
