import axios, { AxiosError, type InternalAxiosRequestConfig } from 'axios';
import { env } from '../config/env';

export const CSRF_COOKIE_NAME = 'XSRF-TOKEN';
export const CSRF_HEADER_NAME = 'X-CSRF-TOKEN';
export const CLIENT_TYPE_HEADER_NAME = 'X-Client-Type';

// Access token is strictly stored in memory — NEVER in localStorage or sessionStorage.
let inMemoryAccessToken: string | null = null;
let onSessionExpiredCallback: (() => void) | null = null;
let activeRefreshPromise: Promise<string | null> | null = null;

export function getAccessToken(): string | null {
  return inMemoryAccessToken;
}

export function setAccessToken(token: string | null): void {
  inMemoryAccessToken = token;
}

export function registerSessionExpiredHandler(handler: (() => void) | null): void {
  onSessionExpiredCallback = handler;
}

export function readCsrfTokenFromCookie(cookieSource: string = document.cookie): string | null {
  const entries = cookieSource.split(';');
  for (const rawEntry of entries) {
    const entry = rawEntry.trim();
    if (entry.startsWith(`${CSRF_COOKIE_NAME}=`)) {
      return decodeURIComponent(entry.slice(CSRF_COOKIE_NAME.length + 1));
    }
  }
  return null;
}

export const apiClient = axios.create({
  baseURL: env.apiBaseUrl,
  withCredentials: true,
  headers: {
    Accept: 'application/json',
    'Content-Type': 'application/json',
    [CLIENT_TYPE_HEADER_NAME]: 'web',
  },
});

const refreshClient = axios.create({
  baseURL: env.apiBaseUrl,
  withCredentials: true,
  headers: {
    Accept: 'application/json',
    'Content-Type': 'application/json',
    [CLIENT_TYPE_HEADER_NAME]: 'web',
  },
});

export interface RefreshSessionResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshTokenExpiresAtUtc: string;
  user: {
    id: string;
    email: string;
    emailConfirmed: boolean;
    isActive: boolean;
    firstName: string;
    lastName: string;
    displayName?: string | null;
    roles: string[];
  };
}

let inFlightCookieRefresh: Promise<RefreshSessionResponse> | null = null;

export async function performCookieRefresh(): Promise<RefreshSessionResponse> {
  if (inFlightCookieRefresh) {
    return inFlightCookieRefresh;
  }

  inFlightCookieRefresh = (async () => {
    const csrfToken = readCsrfTokenFromCookie();
    const headers: Record<string, string> = {};
    if (csrfToken) {
      headers[CSRF_HEADER_NAME] = csrfToken;
    }

    const response = await refreshClient.post<RefreshSessionResponse>('/v1/auth/refresh', {}, { headers });
    const data = response.data;
    setAccessToken(data.accessToken);
    return data;
  })().finally(() => {
    // Keep the settled promise briefly so React StrictMode double-effects share it
    setTimeout(() => {
      inFlightCookieRefresh = null;
    }, 500);
  });

  return inFlightCookieRefresh;
}

apiClient.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  if (inMemoryAccessToken) {
    config.headers.Authorization = `Bearer ${inMemoryAccessToken}`;
  }

  // Attach double-submit CSRF token for cookie-based auth mutations
  if (config.url?.includes('/auth/refresh') || config.url?.includes('/auth/logout')) {
    const csrfToken = readCsrfTokenFromCookie();
    if (csrfToken) {
      config.headers[CSRF_HEADER_NAME] = csrfToken;
    }
  }

  return config;
});

interface RetryableRequestConfig extends InternalAxiosRequestConfig {
  _retry?: boolean;
}

apiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const originalRequest = error.config as RetryableRequestConfig | undefined;
    const status = error.response?.status;

    const isAuthEndpoint =
      originalRequest?.url?.includes('/v1/auth/login') ||
      originalRequest?.url?.includes('/v1/auth/register') ||
      originalRequest?.url?.includes('/v1/auth/refresh') ||
      originalRequest?.url?.includes('/v1/auth/logout');

    if (status === 401 && originalRequest && !originalRequest._retry && !isAuthEndpoint) {
      originalRequest._retry = true;

      try {
        if (!activeRefreshPromise) {
          activeRefreshPromise = performCookieRefresh()
            .then((res) => res.accessToken)
            .catch(() => null)
            .finally(() => {
              activeRefreshPromise = null;
            });
        }

        const newToken = await activeRefreshPromise;
        if (newToken) {
          originalRequest.headers.Authorization = `Bearer ${newToken}`;
          return apiClient(originalRequest);
        }
      } catch {
        // Handled below
      }

      setAccessToken(null);
      onSessionExpiredCallback?.();
    }

    return Promise.reject(error);
  },
);

export function extractApiErrorMessage(error: unknown, fallback = 'Something went wrong.'): string {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as
      | { detail?: string; title?: string; errors?: Record<string, string[]> }
      | undefined;

    if (data?.errors) {
      const firstKey = Object.keys(data.errors)[0];
      if (firstKey && data.errors[firstKey]?.length) {
        return data.errors[firstKey][0];
      }
    }

    if (data?.detail) {
      return data.detail;
    }
    if (data?.title) {
      return data.title;
    }
    if (error.message) {
      return error.message;
    }
  }

  if (error instanceof Error) {
    return error.message;
  }

  return fallback;
}
