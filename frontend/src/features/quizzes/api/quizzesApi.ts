import { apiClient } from '../../../lib/apiClient';

export interface QuizListItem {
  id: string;
  courseId?: string | null;
  title: string;
  description: string;
  category: string;
  difficulty: 'Beginner' | 'Intermediate' | 'Advanced' | string;
  passingScorePercentage: number;
  timeLimitMinutes: number;
  questionCount: number;
  attemptsCount: number;
  bestScorePercentage?: number | null;
  hasPassed: boolean;
}

export interface QuizQuestionPublic {
  id: string;
  orderIndex: number;
  prompt: string;
  optionA: string;
  optionB: string;
  optionC: string;
  optionD: string;
}

export interface QuizAttemptSummary {
  id: string;
  correctAnswers: number;
  totalQuestions: number;
  scorePercentage: number;
  passed: boolean;
  submittedAtUtc: string;
}

export interface QuizDetail {
  id: string;
  courseId?: string | null;
  title: string;
  description: string;
  category: string;
  difficulty: string;
  passingScorePercentage: number;
  timeLimitMinutes: number;
  questions: QuizQuestionPublic[];
  recentAttempts: QuizAttemptSummary[];
}

export interface QuestionReview {
  questionId: string;
  selectedOption: string;
  correctOption: string;
  isCorrect: boolean;
  explanation: string;
}

export interface QuizAttemptResult {
  attemptId: string;
  quizId: string;
  correctAnswers: number;
  totalQuestions: number;
  scorePercentage: number;
  passed: boolean;
  submittedAtUtc: string;
  review: QuestionReview[];
}

export async function fetchQuizzesCatalog(params?: {
  search?: string;
  difficulty?: string;
}): Promise<QuizListItem[]> {
  const { data } = await apiClient.get<QuizListItem[]>('/v1/quizzes', { params });
  return data;
}

export async function fetchQuizDetail(quizId: string): Promise<QuizDetail> {
  const { data } = await apiClient.get<QuizDetail>(`/v1/quizzes/${quizId}`);
  return data;
}

export async function submitQuizAttempt(
  quizId: string,
  answers: Array<{ questionId: string; selectedOption: 'A' | 'B' | 'C' | 'D' }>,
): Promise<QuizAttemptResult> {
  const { data } = await apiClient.post<QuizAttemptResult>(`/v1/quizzes/${quizId}/attempts`, {
    answers,
  });
  return data;
}
