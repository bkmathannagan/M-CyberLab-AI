import { apiClient } from '../../../lib/apiClient';

export interface BadgeItem {
  code: string;
  name: string;
  description: string;
  earned: boolean;
  currentProgress: number;
  targetProgress: number;
}

export interface CertificateItem {
  id: string;
  title: string;
  recipientName: string;
  verificationCode: string;
  issuedAtUtc: string;
  courseId?: string | null;
  practiceLabId?: string | null;
}

export interface CertificateVerificationResult {
  isValid: boolean;
  verificationCode: string;
  title: string;
  recipientName: string;
  issuedAtUtc: string;
}

export interface LeaderboardEntry {
  rank: number;
  displayName: string;
  totalPoints: number;
  completedLabs: number;
  passedQuizzes: number;
  completedLessons: number;
}

export interface NotificationItem {
  id: string;
  title: string;
  message: string;
  category: string;
  isRead: boolean;
  createdAtUtc: string;
}

export interface AchievementsSummary {
  totalPoints: number;
  earnedBadgesCount: number;
  totalBadgesCount: number;
  badges: BadgeItem[];
  certificates: CertificateItem[];
  leaderboard: LeaderboardEntry[];
  unreadNotificationsCount: number;
}

export async function fetchAchievementsSummary(): Promise<AchievementsSummary> {
  const { data } = await apiClient.get<AchievementsSummary>('/v1/achievements');
  return data;
}

export async function fetchNotifications(): Promise<NotificationItem[]> {
  const { data } = await apiClient.get<NotificationItem[]>('/v1/notifications');
  return data;
}

export async function markAllNotificationsRead(): Promise<void> {
  await apiClient.put('/v1/notifications/read-all');
}

export async function verifyCertificateCode(code: string): Promise<CertificateVerificationResult> {
  const { data } = await apiClient.get<CertificateVerificationResult>(
    `/v1/certificates/verify/${encodeURIComponent(code.trim())}`,
  );
  return data;
}
