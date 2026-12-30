import { apiClient } from '../../../lib/apiClient';

export interface CourseListItem {
  id: string;
  title: string;
  slug: string;
  summary: string;
  category: string;
  difficulty: 'Beginner' | 'Intermediate' | 'Advanced' | string;
  estimatedDurationMinutes: number;
  thumbnailUrl?: string | null;
  isPublished: boolean;
  lessonCount: number;
  isEnrolled: boolean;
  completedLessonsCount: number;
  progressPercentage: number;
}

export interface LessonItem {
  id: string;
  courseId: string;
  title: string;
  summary: string;
  contentMarkdown: string;
  orderIndex: number;
  estimatedMinutes: number;
  isPublished: boolean;
  isCompleted: boolean;
  completedAtUtc?: string | null;
}

export interface CourseDetail {
  id: string;
  title: string;
  slug: string;
  summary: string;
  description: string;
  category: string;
  difficulty: string;
  estimatedDurationMinutes: number;
  thumbnailUrl?: string | null;
  isPublished: boolean;
  instructorId?: string | null;
  isEnrolled: boolean;
  enrolledAtUtc?: string | null;
  completedAtUtc?: string | null;
  completedLessonsCount: number;
  totalLessonsCount: number;
  progressPercentage: number;
  lessons: LessonItem[];
}

export interface CreateCoursePayload {
  title: string;
  summary: string;
  description: string;
  category: string;
  difficulty: 'Beginner' | 'Intermediate' | 'Advanced';
  estimatedDurationMinutes: number;
  isPublished: boolean;
}

export interface CreateLessonPayload {
  title: string;
  summary: string;
  contentMarkdown: string;
  orderIndex: number;
  estimatedMinutes: number;
  isPublished: boolean;
}

export async function fetchCoursesCatalog(params?: {
  search?: string;
  difficulty?: string;
  includeUnpublished?: boolean;
}): Promise<CourseListItem[]> {
  const { data } = await apiClient.get<CourseListItem[]>('/v1/courses', { params });
  return data;
}

export async function fetchCourseDetail(courseId: string): Promise<CourseDetail> {
  const { data } = await apiClient.get<CourseDetail>(`/v1/courses/${courseId}`);
  return data;
}

export async function createCourse(payload: CreateCoursePayload): Promise<CourseDetail> {
  const { data } = await apiClient.post<CourseDetail>('/v1/courses', payload);
  return data;
}

export async function addLessonToCourse(
  courseId: string,
  payload: CreateLessonPayload,
): Promise<LessonItem> {
  const { data } = await apiClient.post<LessonItem>(`/v1/courses/${courseId}/lessons`, payload);
  return data;
}

export async function enrollInCourse(courseId: string): Promise<void> {
  await apiClient.post(`/v1/courses/${courseId}/enroll`);
}

export async function unenrollFromCourse(courseId: string): Promise<void> {
  await apiClient.delete(`/v1/courses/${courseId}/enroll`);
}

export async function setLessonCompletion(
  courseId: string,
  lessonId: string,
  isCompleted: boolean,
): Promise<void> {
  await apiClient.put(`/v1/courses/${courseId}/lessons/${lessonId}/progress`, {
    isCompleted,
  });
}
