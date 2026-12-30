import { apiClient } from '../../../lib/apiClient';

export interface OrganizationListItem {
  id: string;
  name: string;
  slug: string;
  domain?: string | null;
  planTier: 'Free' | 'Pro' | 'Enterprise' | string;
  maxSeats: number;
  activeMembersCount: number;
  currentUserOrgRole: string;
  isActive: boolean;
  createdAtUtc: string;
}

export interface OrganizationMember {
  userId: string;
  email: string;
  displayName: string;
  orgRole: string;
  joinedAtUtc: string;
  totalPoints: number;
  completedLabs: number;
  passedQuizzes: number;
  completedLessons: number;
}

export interface OrganizationDetail {
  id: string;
  name: string;
  slug: string;
  domain?: string | null;
  planTier: 'Free' | 'Pro' | 'Enterprise' | string;
  maxSeats: number;
  activeMembersCount: number;
  currentUserOrgRole: string;
  isActive: boolean;
  teamTotalPoints: number;
  teamCompletedLabs: number;
  teamPassedQuizzes: number;
  createdAtUtc: string;
  members: OrganizationMember[];
}

export async function fetchMyOrganizations(): Promise<OrganizationListItem[]> {
  const { data } = await apiClient.get<OrganizationListItem[]>('/v1/organizations/mine');
  return data;
}

export async function fetchOrganizationDetail(orgId: string): Promise<OrganizationDetail> {
  const { data } = await apiClient.get<OrganizationDetail>(`/v1/organizations/${orgId}`);
  return data;
}

export async function createOrganization(payload: {
  name: string;
  domain?: string;
}): Promise<OrganizationDetail> {
  const { data } = await apiClient.post<OrganizationDetail>('/v1/organizations', payload);
  return data;
}

export async function addOrganizationMember(
  orgId: string,
  payload: { email: string; orgRole: 'Manager' | 'Member' },
): Promise<OrganizationDetail> {
  const { data } = await apiClient.post<OrganizationDetail>(
    `/v1/organizations/${orgId}/members`,
    payload,
  );
  return data;
}

export async function removeOrganizationMember(
  orgId: string,
  memberUserId: string,
): Promise<OrganizationDetail> {
  const { data } = await apiClient.delete<OrganizationDetail>(
    `/v1/organizations/${orgId}/members/${memberUserId}`,
  );
  return data;
}

export async function updateOrganizationPlan(
  orgId: string,
  planTier: 'Free' | 'Pro' | 'Enterprise',
): Promise<OrganizationDetail> {
  const { data } = await apiClient.put<OrganizationDetail>(`/v1/organizations/${orgId}/plan`, {
    planTier,
  });
  return data;
}
