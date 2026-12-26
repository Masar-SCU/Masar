import { create } from 'zustand';
import type { AuthResponse, UserRole } from '../types/api.ts';
import {
  api,
  refreshAccessToken,
  setAccessToken,
  setAuthFailureHandler,
} from '../lib/api.ts';
import { clearLegacyAuthStorage } from '../lib/auth.ts';

export type AuthStatus = 'checking' | 'authenticated' | 'unauthenticated';

interface AuthState {
  status: AuthStatus;
  role: UserRole | null;
  bootstrap: () => Promise<void>;
  setSession: (auth: AuthResponse) => void;
  clearSession: () => void;
  logout: () => Promise<void>;
}

let bootstrapInFlight: Promise<void> | null = null;

export const useAuthStore = create<AuthState>((set, get) => ({
  status: 'checking',
  role: null,

  bootstrap: () => {
    if (get().status !== 'checking') return Promise.resolve();
    if (bootstrapInFlight) return bootstrapInFlight;

    bootstrapInFlight = refreshAccessToken()
      .then((auth) => {
        set({ status: 'authenticated', role: auth.role });
      })
      .catch(() => {
        set({ status: 'unauthenticated', role: null });
      })
      .finally(() => {
        bootstrapInFlight = null;
      });
    return bootstrapInFlight;
  },

  setSession: (auth) => {
    setAccessToken(auth.accessToken);
    set({ status: 'authenticated', role: auth.role });
  },

  clearSession: () => {
    setAccessToken(null);
    clearLegacyAuthStorage();
    set({ status: 'unauthenticated', role: null });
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
