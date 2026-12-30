import { apiClient } from '../../../lib/apiClient';

export interface PracticeLabListItem {
  id: string;
  courseId?: string | null;
  title: string;
  slug: string;
  summary: string;
  category: string;
  difficulty: 'Beginner' | 'Intermediate' | 'Advanced' | string;
  estimatedMinutes: number;
  taskCount: number;
  totalPoints: number;
  isStarted: boolean;
  isCompleted: boolean;
  completedTasksCount: number;
  progressPercentage: number;
}

export interface LabTaskItem {
  id: string;
  orderIndex: number;
  title: string;
  instructions: string;
  hint?: string | null;
  requiresFlag: boolean;
  points: number;
  isCompleted: boolean;
}

export interface PracticeLabDetail {
  id: string;
  courseId?: string | null;
  title: string;
  slug: string;
  summary: string;
  scenarioMarkdown: string;
  category: string;
  difficulty: string;
  estimatedMinutes: number;
  isStarted: boolean;
  isCompleted: boolean;
  startedAtUtc?: string | null;
  completedAtUtc?: string | null;
  earnedPoints: number;
  totalPoints: number;
  completedTasksCount: number;
  totalTasksCount: number;
  progressPercentage: number;
  tasks: LabTaskItem[];
}

export interface LabTaskCompletionResult {
  labId: string;
  taskId: string;
  taskCompleted: boolean;
  labCompleted: boolean;
  completedTasksCount: number;
  totalTasksCount: number;
  earnedPoints: number;
  totalPoints: number;
  progressPercentage: number;
}

export async function fetchLabsCatalog(params?: {
  search?: string;
  difficulty?: string;
}): Promise<PracticeLabListItem[]> {
  const { data } = await apiClient.get<PracticeLabListItem[]>('/v1/labs', { params });
  return data;
}

export async function fetchLabDetail(labId: string): Promise<PracticeLabDetail> {
  const { data } = await apiClient.get<PracticeLabDetail>(`/v1/labs/${labId}`);
  return data;
}

export async function startPracticeLab(labId: string): Promise<PracticeLabDetail> {
  const { data } = await apiClient.post<PracticeLabDetail>(`/v1/labs/${labId}/start`);
  return data;
}

export async function completeLabTask(
  labId: string,
  taskId: string,
  flag?: string,
): Promise<LabTaskCompletionResult> {
  const { data } = await apiClient.post<LabTaskCompletionResult>(
    `/v1/labs/${labId}/tasks/${taskId}/complete`,
    { flag: flag?.trim() ? flag.trim() : null },
  );
  return data;
}
