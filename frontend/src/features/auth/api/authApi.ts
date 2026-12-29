import { apiClient, performCookieRefresh, setAccessToken } from '../../../lib/apiClient';

export interface AuthenticatedUser {
  id: string;
  email: string;
  emailConfirmed: boolean;
  isActive: boolean;
  firstName: string;
  lastName: string;
  displayName?: string | null;
  roles: string[];
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshTokenExpiresAtUtc: string;
  user: AuthenticatedUser;
}

export interface RegisterPayload {
  email: string;
  password: string;
  confirmPassword: string;
  firstName: string;
  lastName: string;
  displayName?: string;
}

export interface LoginPayload {
  email: string;
  password: string;
}

export async function registerUser(payload: RegisterPayload): Promise<AuthResponse> {
  const { data } = await apiClient.post<AuthResponse>('/v1/auth/register', payload);
  setAccessToken(data.accessToken);
  return data;
}

export async function loginUser(payload: LoginPayload): Promise<AuthResponse> {
  const { data } = await apiClient.post<AuthResponse>('/v1/auth/login', payload);
  setAccessToken(data.accessToken);
  return data;
}

export async function refreshAuthSession(): Promise<AuthResponse> {
  return performCookieRefresh();
}

export async function logoutUser(revokeAllSessions = false): Promise<void> {
  try {
    await apiClient.post('/v1/auth/logout', { revokeAllSessions });
  } finally {
    setAccessToken(null);
  }
}
