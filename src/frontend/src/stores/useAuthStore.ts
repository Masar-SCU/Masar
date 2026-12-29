import { create } from 'zustand';
import type { AuthResponse, UserRole } from '../types/api.ts';
import {
  api,
  ApiClientError,
  getSessionEpoch,
  invalidateSession,
  refreshAccessToken,
  setAccessToken,
  setAuthFailureHandler,
} from '../lib/api.ts';
import { clearLegacyAuthStorage, getCorrelationId } from '../lib/auth.ts';

export type AuthStatus = 'checking' | 'authenticated' | 'unauthenticated' | 'error';

const LOGOUT_TIMEOUT_MS = 5000;

interface AuthState {
  status: AuthStatus;
  role: UserRole | null;
  isLoggingOut: boolean;
  preserveReturnPath: boolean;
  bootstrapError: string | null;
  bootstrapCorrelationId: string | null;
  bootstrap: () => Promise<void>;
  setSession: (auth: AuthResponse) => void;
  clearSession: (options?: { preserveReturnPath?: boolean }) => void;
  logout: () => Promise<void>;
}

let bootstrapInFlight: Promise<void> | null = null;
let logoutInFlight: Promise<void> | null = null;

export const useAuthStore = create<AuthState>((set, get) => ({
  status: 'checking',
  role: null,
  isLoggingOut: false,
  preserveReturnPath: true,
  bootstrapError: null,
  bootstrapCorrelationId: null,

  bootstrap: () => {
    const currentStatus = get().status;
    if (currentStatus !== 'checking' && currentStatus !== 'error') return Promise.resolve();
    if (bootstrapInFlight) return bootstrapInFlight;

    const epochAtStart = getSessionEpoch();
    set({ status: 'checking', bootstrapError: null, bootstrapCorrelationId: null });
    const promise = refreshAccessToken()
      .then((auth) => {
        if (epochAtStart !== getSessionEpoch()) return;
        set({
          status: 'authenticated',
          role: auth.role,
          preserveReturnPath: true,
          bootstrapError: null,
          bootstrapCorrelationId: null,
        });
      })
      .catch((err) => {
        if (epochAtStart !== getSessionEpoch()) return;
        const status = err instanceof ApiClientError ? err.status : undefined;
        if (status === 401) {
          set({
            status: 'unauthenticated',
            role: null,
            bootstrapError: null,
            bootstrapCorrelationId: null,
          });
          return;
        }
        set({
          status: 'error',
          role: null,
          bootstrapError: err instanceof Error ? err.message : 'Unable to reach Masar API.',
          bootstrapCorrelationId: getCorrelationId(err) ?? null,
        });
      })
      .finally(() => {
        if (bootstrapInFlight === promise) {
          bootstrapInFlight = null;
        }
      });
    bootstrapInFlight = promise;
    return promise;
  },

  setSession: (auth) => {
    invalidateSession();
    bootstrapInFlight = null;
    logoutInFlight = null;
    setAccessToken(auth.accessToken);
    set({
      status: 'authenticated',
      role: auth.role,
      isLoggingOut: false,
      preserveReturnPath: true,
      bootstrapError: null,
      bootstrapCorrelationId: null,
    });
  },

  clearSession: (options) => {
    invalidateSession();
    bootstrapInFlight = null;
    setAccessToken(null);
    clearLegacyAuthStorage();
    set({
      status: 'unauthenticated',
      role: null,
      isLoggingOut: false,
      preserveReturnPath: options?.preserveReturnPath ?? true,
      bootstrapError: null,
      bootstrapCorrelationId: null,
    });
  },

  logout: () => {
    if (logoutInFlight) return logoutInFlight;

    // Bump epoch and drop bearer token immediately so in-flight calls cannot use or restore it.
    const epochAtStart = invalidateSession();
    bootstrapInFlight = null;
    setAccessToken(null);
    set({ isLoggingOut: true });

    const promise: Promise<void> = api
      .post<void>('/api/auth/logout', undefined, { timeout: LOGOUT_TIMEOUT_MS })
      .then(() => undefined)
      .catch(() => {
        // Client cleanup must proceed even if network or server revocation fails.
      })
      .finally(() => {
        if (logoutInFlight === promise) {
          logoutInFlight = null;
        }
        if (epochAtStart === getSessionEpoch()) {
          get().clearSession({ preserveReturnPath: false });
        }
      });

    logoutInFlight = promise;
    return promise;
  },
}));

setAuthFailureHandler(() => {
  useAuthStore.getState().clearSession({ preserveReturnPath: true });
});
