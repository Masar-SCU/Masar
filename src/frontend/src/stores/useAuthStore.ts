import { create } from 'zustand';
import type { AuthResponse, UserRole } from '../types/api.ts';
import {
  api,
  ApiClientError,
  refreshAccessToken,
  setAccessToken,
  setAuthFailureHandler,
} from '../lib/api.ts';
import { clearLegacyAuthStorage, getCorrelationId } from '../lib/auth.ts';

export type AuthStatus = 'checking' | 'authenticated' | 'unauthenticated' | 'error';

interface AuthState {
  status: AuthStatus;
  role: UserRole | null;
  bootstrapError: string | null;
  bootstrapCorrelationId: string | null;
  bootstrap: () => Promise<void>;
  setSession: (auth: AuthResponse) => void;
  clearSession: () => void;
  logout: () => Promise<void>;
}

let bootstrapInFlight: Promise<void> | null = null;

export const useAuthStore = create<AuthState>((set, get) => ({
  status: 'checking',
  role: null,
  bootstrapError: null,
  bootstrapCorrelationId: null,

  bootstrap: () => {
    const currentStatus = get().status;
    if (currentStatus !== 'checking' && currentStatus !== 'error') return Promise.resolve();
    if (bootstrapInFlight) return bootstrapInFlight;

    set({ status: 'checking', bootstrapError: null, bootstrapCorrelationId: null });
    bootstrapInFlight = refreshAccessToken()
      .then((auth) => {
        set({
          status: 'authenticated',
          role: auth.role,
          bootstrapError: null,
          bootstrapCorrelationId: null,
        });
      })
      .catch((err) => {
        const status = err instanceof ApiClientError ? err.status : undefined;
        if (status === 401 || status === 403) {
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
        bootstrapInFlight = null;
      });
    return bootstrapInFlight;
  },

  setSession: (auth) => {
    setAccessToken(auth.accessToken);
    set({
      status: 'authenticated',
      role: auth.role,
      bootstrapError: null,
      bootstrapCorrelationId: null,
    });
  },

  clearSession: () => {
    setAccessToken(null);
    clearLegacyAuthStorage();
    set({
      status: 'unauthenticated',
      role: null,
      bootstrapError: null,
      bootstrapCorrelationId: null,
    });
  },

  logout: async () => {
    try {
      await api.post('/api/auth/logout');
    } catch {
      // Client cleanup must proceed even if network or server revocation fails.
    } finally {
      get().clearSession();
    }
  },
}));

setAuthFailureHandler(() => {
  useAuthStore.getState().clearSession();
});
