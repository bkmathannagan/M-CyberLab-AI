import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import {
  Activity,
  Award,
  BookOpen,
  CheckCircle2,
  Compass,
  FlaskConical,
  RefreshCw,
  TrendingUp,
} from 'lucide-react';
import { useI18n } from '../../../app/providers/I18nProvider';
import { Button } from '../../../components/ui/Button';
import { Card } from '../../../components/ui/Card';
import {
  EmptyState,
  ErrorState,
  SkeletonCard,
} from '../../../components/ui/FeedbackStates';
import { extractApiErrorMessage } from '../../../lib/apiClient';
import { fetchDashboardSummary } from '../api/dashboardApi';

export function DashboardPage() {
  const { t } = useI18n();

  const {
    data,
    isLoading,
    isError,
    error,
    refetch,
    isFetching,
  } = useQuery({
    queryKey: ['dashboard'],
    queryFn: fetchDashboardSummary,
  });

  if (isLoading) {
    return (
      <div className="space-y-6">
        <SkeletonCard className="h-28" />
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
          <SkeletonCard />
          <SkeletonCard />
          <SkeletonCard />
          <SkeletonCard />
        </div>
        <div className="grid gap-6 lg:grid-cols-3">
          <SkeletonCard className="h-64 lg:col-span-2" />
          <SkeletonCard className="h-64" />
        </div>
      </div>
    );
  }

  if (isError || !data) {
    return (
      <ErrorState
        title={t.dashboard.errorTitle}
        message={extractApiErrorMessage(error, 'Failed to fetch dashboard summary.')}
        onRetry={() => void refetch()}
        retryLabel={t.common.retry}
      />
    );
  }

  const { learningProgress } = data;

  return (
    <div className="space-y-6">
      {/* 1. Welcome Message Widget */}
      <Card className="relative overflow-hidden border-[#8B5CF6]/30">
        <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
          <div>
            <p className="text-xs font-semibold uppercase tracking-wider text-[#22C55E]">
              {t.tagline}
            </p>
            <h1 className="mt-1 text-2xl font-bold text-cl-text sm:text-3xl">
              {t.dashboard.welcomePrefix} {data.displayName}
            </h1>
            <p className="mt-1 text-sm text-cl-secondary">{t.dashboard.welcomeSubtitle}</p>
            <p className="mt-2 text-xs text-cl-secondary">
              {t.dashboard.lastLogin}:{' '}
              <span className="font-medium text-cl-text">
                {data.lastLoginAtUtc
                  ? new Date(data.lastLoginAtUtc).toLocaleString()
                  : t.dashboard.firstSession}
              </span>
            </p>
          </div>

          <Button
            variant="secondary"
            size="sm"
            onClick={() => void refetch()}
            isLoading={isFetching}
            className="self-start sm:self-center"
          >
            <RefreshCw className="h-3.5 w-3.5" />
            {t.dashboard.refreshData}
          </Button>
        </div>
      </Card>

      {/* 2. Learning Progress Widget */}
      <Card>
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-2.5">
            <div className="rounded-lg bg-[#8B5CF6]/15 p-2 text-[#8B5CF6]">
              <TrendingUp className="h-5 w-5" />
            </div>
            <div>
              <h2 className="text-base font-bold text-cl-text">{t.dashboard.learningProgress}</h2>
              <p className="text-xs text-cl-secondary">{t.dashboard.overallCompletion}</p>
            </div>
          </div>
          <span className="text-2xl font-extrabold text-[#8B5CF6]">
            {learningProgress.overallPercentage}%
          </span>
        </div>
        <div className="mt-4 h-2.5 w-full overflow-hidden rounded-full bg-cl-bg">
          <div
            className="h-full rounded-full bg-gradient-to-r from-[#8B5CF6] to-[#22C55E] transition-all duration-500"
            style={{ width: `${Math.min(100, Math.max(0, learningProgress.overallPercentage))}%` }}
          />
        </div>
      </Card>

      {/* 3-6. Core KPI Widgets: Enrolled Courses, Completed Lessons, Practice Labs, Quiz Performance */}
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <Card>
          <div className="flex items-center justify-between">
            <span className="text-xs font-medium text-cl-secondary">
              {t.dashboard.enrolledCourses}
            </span>
            <BookOpen className="h-4 w-4 text-[#8B5CF6]" />
          </div>
          <p className="mt-3 text-3xl font-bold text-cl-text">
            {learningProgress.enrolledCoursesCount}
          </p>
        </Card>

        <Card>
          <div className="flex items-center justify-between">
            <span className="text-xs font-medium text-cl-secondary">
              {t.dashboard.completedLessons}
            </span>
            <CheckCircle2 className="h-4 w-4 text-[#22C55E]" />
          </div>
          <p className="mt-3 text-3xl font-bold text-cl-text">
            {learningProgress.completedLessonsCount}
            <span className="text-sm font-normal text-cl-secondary">
              {' '}
              / {learningProgress.totalLessonsCount}
            </span>
          </p>
        </Card>

        <Card>
          <div className="flex items-center justify-between">
            <span className="text-xs font-medium text-cl-secondary">
              {t.dashboard.practiceLabs}
            </span>
            <FlaskConical className="h-4 w-4 text-[#8B5CF6]" />
          </div>
          <p className="mt-3 text-3xl font-bold text-cl-text">
            {learningProgress.completedLabsCount}
            <span className="text-sm font-normal text-cl-secondary">
              {' '}
              / {learningProgress.totalLabsCount}
            </span>
          </p>
        </Card>

        <Card>
          <div className="flex items-center justify-between">
            <span className="text-xs font-medium text-cl-secondary">
              {t.dashboard.quizPerformance}
            </span>
            <Award className="h-4 w-4 text-[#22C55E]" />
          </div>
          <p className="mt-3 text-3xl font-bold text-cl-text">
            {learningProgress.averageQuizScore !== null
              ? `${learningProgress.averageQuizScore.toFixed(0)}%`
              : '—'}
          </p>
          <p className="mt-1 text-xs text-cl-secondary">
            {learningProgress.completedQuizzesCount > 0
              ? `${t.dashboard.averageScore} (${learningProgress.completedQuizzesCount})`
              : t.dashboard.noQuizzesYet}
          </p>
        </Card>
      </div>

      {/* Enrolled Courses List + Recent Activities + Recommended Learning */}
      <div className="grid gap-6 lg:grid-cols-3">
        {/* Enrolled Courses Detail */}
        <Card className="lg:col-span-2">
          <div className="mb-4 flex items-center gap-2">
            <BookOpen className="h-4 w-4 text-[#8B5CF6]" />
            <h2 className="text-base font-bold text-cl-text">{t.dashboard.enrolledCourses}</h2>
          </div>

          {data.enrolledCourses.length === 0 ? (
            <EmptyState
              title={t.dashboard.noCoursesTitle}
              description={t.dashboard.noCoursesDesc}
              icon={<BookOpen className="h-5 w-5" />}
            />
          ) : (
            <div className="space-y-3">
              {data.enrolledCourses.map((course) => (
                <Link
                  key={course.id}
                  to={`/courses/${course.id}`}
                  className="block rounded-lg border border-cl bg-cl-bg p-4 transition-colors hover:border-[#8B5CF6]"
                >
                  <div className="flex items-center justify-between">
                    <div>
                      <p className="text-sm font-semibold text-cl-text">{course.title}</p>
                      <p className="text-xs text-cl-secondary">{course.category}</p>
                    </div>
                    <span className="text-sm font-bold text-[#22C55E]">
                      {course.progressPercentage}%
                    </span>
                  </div>
                </Link>
              ))}
            </div>
          )}
        </Card>

        {/* 7. Recent Activities Widget */}
        <Card>
          <div className="mb-4 flex items-center gap-2">
            <Activity className="h-4 w-4 text-[#22C55E]" />
            <h2 className="text-base font-bold text-cl-text">{t.dashboard.recentActivities}</h2>
          </div>

          {data.recentActivities.length === 0 ? (
            <EmptyState
              title={t.dashboard.noActivitiesTitle}
              description={t.dashboard.noActivitiesDesc}
              icon={<Activity className="h-5 w-5" />}
            />
          ) : (
            <ul className="space-y-3">
              {data.recentActivities.map((item) => (
                <li
                  key={item.id}
                  className="rounded-lg border border-cl bg-cl-bg/70 p-3"
                >
                  <p className="text-xs font-semibold text-cl-text">{item.title}</p>
                  <p className="mt-0.5 text-[11px] text-cl-secondary">{item.description}</p>
                  <p className="mt-1 text-[10px] text-cl-secondary/80">
                    {new Date(item.occurredAtUtc).toLocaleString()}
                  </p>
                </li>
              ))}
            </ul>
          )}
        </Card>
      </div>

      {/* 8. Recommended Learning Widget */}
      <Card>
        <div className="mb-4 flex items-center justify-between">
          <div className="flex items-center gap-2">
            <Compass className="h-4 w-4 text-[#8B5CF6]" />
            <h2 className="text-base font-bold text-cl-text">{t.dashboard.recommendedLearning}</h2>
          </div>
          <Link to="/courses" className="text-xs font-semibold text-[#8B5CF6] hover:underline">
            {t.nav.courses} →
          </Link>
        </div>

        {data.recommendedLearning.length === 0 ? (
          <EmptyState
            title={t.dashboard.noRecommendationsTitle}
            description={t.dashboard.noRecommendationsDesc}
            icon={<Compass className="h-5 w-5" />}
          />
        ) : (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {data.recommendedLearning.map((rec) => (
              <Link
                key={rec.id}
                to={`/courses/${rec.id}`}
                className="block rounded-lg border border-cl bg-cl-bg p-4 transition-colors hover:border-[#8B5CF6]"
              >
                <span className="rounded-full bg-[#8B5CF6]/15 px-2.5 py-0.5 text-[10px] font-semibold text-[#8B5CF6]">
                  {rec.difficulty}
                </span>
                <p className="mt-2 text-sm font-semibold text-cl-text">{rec.title}</p>
                <p className="mt-1 text-xs text-cl-secondary">{rec.category}</p>
              </Link>
            ))}
          </div>
        )}
      </Card>
    </div>
  );
}
