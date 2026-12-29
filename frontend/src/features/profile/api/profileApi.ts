import { apiClient } from '../../../lib/apiClient';

export interface UserProfile {
  userId: string;
  email: string;
  emailConfirmed: boolean;
  isActive: boolean;
  roles: string[];
  firstName: string;
  lastName: string;
  displayName?: string | null;
  bio?: string | null;
  avatarUrl?: string | null;
  organization?: string | null;
  jobTitle?: string | null;
  countryCode?: string | null;
  createdAtUtc: string;
  updatedAtUtc?: string | null;
}

export interface UpdateProfilePayload {
  firstName: string;
  lastName: string;
  displayName?: string;
  bio?: string;
  avatarUrl?: string;
  organization?: string;
  jobTitle?: string;
  countryCode?: string;
}

export async function fetchUserProfile(): Promise<UserProfile> {
  const { data } = await apiClient.get<UserProfile>('/v1/users/profile');
  return data;
}

export async function updateUserProfile(payload: UpdateProfilePayload): Promise<UserProfile> {
  const { data } = await apiClient.put<UserProfile>('/v1/users/profile', payload);
  return data;
}
