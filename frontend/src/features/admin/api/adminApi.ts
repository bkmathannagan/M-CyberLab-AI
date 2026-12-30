import { apiClient } from '../../../lib/apiClient';

export interface RoleCountItem {
  role: string;
  userCount: number;
}

export interface AdminAuditLogItem {
  id: string;
  actorUserId: string;
  actorEmail: string;
  action: string;
  targetEntityType: string;
  targetEntityId: string;
  summary: string;
  occurredAtUtc: string;
}

export interface AdminOverview {
  totalUsers: number;
  activeUsers: number;
  inactiveUsers: number;
  totalCourses: number;
  publishedCourses: number;
  totalQuizzes: number;
  totalQuizAttempts: number;
  totalPracticeLabs: number;
  completedLabSessions: number;
  totalTutorConversations: number;
  roleDistribution: RoleCountItem[];
  recentAuditLogs: AdminAuditLogItem[];
}

export interface AdminUserItem {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  displayName: string;
  isActive: boolean;
  emailConfirmed: boolean;
  createdAtUtc: string;
  lastLoginAtUtc?: string | null;
  roles: string[];
}

export async function fetchAdminOverview(): Promise<AdminOverview> {
  const { data } = await apiClient.get<AdminOverview>('/v1/admin/overview');
  return data;
}

export async function fetchAdminUsers(params?: {
  search?: string;
  role?: string;
}): Promise<AdminUserItem[]> {
  const { data } = await apiClient.get<AdminUserItem[]>('/v1/admin/users', { params });
  return data;
}

export async function updateAdminUserStatus(
  userId: string,
  isActive: boolean,
): Promise<AdminUserItem> {
  const { data } = await apiClient.put<AdminUserItem>(`/v1/admin/users/${userId}/status`, {
    isActive,
  });
  return data;
}

export async function updateAdminUserRoles(
  userId: string,
  roles: string[],
): Promise<AdminUserItem> {
  const { data } = await apiClient.put<AdminUserItem>(`/v1/admin/users/${userId}/roles`, {
    roles,
  });
  return data;
}
