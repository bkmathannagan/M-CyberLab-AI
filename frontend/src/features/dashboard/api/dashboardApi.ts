import { apiClient } from '../../../lib/apiClient';

export interface DashboardLearningProgress {
  overallPercentage: number;
  enrolledCoursesCount: number;
  completedLessonsCount: number;
  totalLessonsCount: number;
  completedLabsCount: number;
  totalLabsCount: number;
  averageQuizScore: number | null;
  completedQuizzesCount: number;
}

export interface DashboardCourseSummary {
  id: string;
  title: string;
  category: string;
  progressPercentage: number;
}

export interface DashboardActivityItem {
  id: string;
  type: string;
  title: string;
  description: string;
  occurredAtUtc: string;
}

export interface DashboardRecommendation {
  id: string;
  title: string;
  category: string;
  difficulty: string;
}

export interface DashboardSummary {
  userId: string;
  displayName: string;
  email: string;
  roles: string[];
  lastLoginAtUtc: string | null;
  learningProgress: DashboardLearningProgress;
  enrolledCourses: DashboardCourseSummary[];
  recentActivities: DashboardActivityItem[];
  recommendedLearning: DashboardRecommendation[];
}

export async function fetchDashboardSummary(): Promise<DashboardSummary> {
  const { data } = await apiClient.get<DashboardSummary>('/v1/dashboard');
  return data;
}
