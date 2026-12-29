import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useState,
  type ReactNode,
} from 'react';
import { useQueryClient } from '@tanstack/react-query';
import {
  loginUser,
  logoutUser,
  refreshAuthSession,
  registerUser,
  type AuthenticatedUser,
  type LoginPayload,
  type RegisterPayload,
} from '../../features/auth/api/authApi';
import {
  readCsrfTokenFromCookie,
  registerSessionExpiredHandler,
  setAccessToken,
} from '../../lib/apiClient';

interface AuthContextValue {
  user: AuthenticatedUser | null;
  isAuthenticated: boolean;
  isInitializing: boolean;
  sessionExpired: boolean;
  clearSessionExpired: () => void;
  login: (payload: LoginPayload) => Promise<AuthenticatedUser>;
  register: (payload: RegisterPayload) => Promise<AuthenticatedUser>;
  logout: (revokeAllSessions?: boolean) => Promise<void>;
  updateUserSummary: (partial: Partial<AuthenticatedUser>) => void;
  hasAnyRole: (roles: string[]) => boolean;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();
  const [user, setUser] = useState<AuthenticatedUser | null>(null);
  const [isInitializing, setIsInitializing] = useState(true);
  const [sessionExpired, setSessionExpired] = useState(false);

  const handleSessionExpired = useCallback(() => {
    setAccessToken(null);
    setUser(null);
    setSessionExpired(true);
    queryClient.clear();
  }, [queryClient]);

  useEffect(() => {
    registerSessionExpiredHandler(handleSessionExpired);
    return () => registerSessionExpiredHandler(null);
  }, [handleSessionExpired]);

  useEffect(() => {
    let active = true;

    async function bootstrapSession() {
      // Only attempt silent cookie refresh if a CSRF cookie is present from a prior session.
      if (!readCsrfTokenFromCookie()) {
        if (active) {
          setIsInitializing(false);
        }
        return;
      }

      try {
        const refreshed = await refreshAuthSession();
        if (active) {
          setUser(refreshed.user);
        }
      } catch {
        setAccessToken(null);
        if (active) {
          setUser(null);
        }
      } finally {
        if (active) {
          setIsInitializing(false);
        }
      }
    }

    void bootstrapSession();
    return () => {
      active = false;
    };
  }, []);

  const login = useCallback(async (payload: LoginPayload) => {
    const response = await loginUser(payload);
    setSessionExpired(false);
    setUser(response.user);
    return response.user;
  }, []);

  const register = useCallback(async (payload: RegisterPayload) => {
    const response = await registerUser(payload);
    setSessionExpired(false);
    setUser(response.user);
    return response.user;
  }, []);

  const logout = useCallback(
    async (revokeAllSessions = false) => {
      try {
        await logoutUser(revokeAllSessions);
      } catch {
        // Clear local session state even if server session already expired
      } finally {
        setAccessToken(null);
        setUser(null);
        setSessionExpired(false);
        queryClient.clear();
      }
    },
    [queryClient],
  );

  const updateUserSummary = useCallback((partial: Partial<AuthenticatedUser>) => {
    setUser((prev) => (prev ? { ...prev, ...partial } : prev));
  }, []);

  const hasAnyRole = useCallback(
    (roles: string[]) => {
      if (!user) return false;
      return roles.some((role) => user.roles.includes(role));
    },
    [user],
  );

  return (
    <AuthContext.Provider
      value={{
        user,
        isAuthenticated: user !== null,
        isInitializing,
        sessionExpired,
        clearSessionExpired: () => setSessionExpired(false),
        login,
        register,
        logout,
        updateUserSummary,
        hasAnyRole,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth must be used inside AuthProvider');
  }
  return ctx;
}
