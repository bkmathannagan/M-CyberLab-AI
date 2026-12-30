import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, BookOpen, CheckCircle2, Circle, Clock, Plus } from 'lucide-react';
import { Link, useParams } from 'react-router-dom';
import { useAuth } from '../../../app/providers/AuthProvider';
import { useI18n } from '../../../app/providers/I18nProvider';
import { Button } from '../../../components/ui/Button';
import { Card } from '../../../components/ui/Card';
import { EmptyState, ErrorState, LoadingSpinner } from '../../../components/ui/FeedbackStates';
import { Input } from '../../../components/ui/Input';
import { extractApiErrorMessage } from '../../../lib/apiClient';
import {
  addLessonToCourse,
  enrollInCourse,
  fetchCourseDetail,
  setLessonCompletion,
  unenrollFromCourse,
  type LessonItem,
} from '../api/coursesApi';

export function CourseDetailPage() {
  const { courseId = '' } = useParams();
  const { hasAnyRole } = useAuth();
  const { language } = useI18n();
  const isTa = language === 'ta';
  const queryClient = useQueryClient();

  const canManage = hasAnyRole(['SuperAdmin', 'Admin', 'Instructor']);

  const [selectedLessonId, setSelectedLessonId] = useState<string | null>(null);
  const [showAddLesson, setShowAddLesson] = useState(false);
  const [lessonTitle, setLessonTitle] = useState('');
  const [lessonSummary, setLessonSummary] = useState('');
  const [lessonContent, setLessonContent] = useState('');
  const [lessonMinutes, setLessonMinutes] = useState(20);

  const { data, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['course-detail', courseId],
    queryFn: () => fetchCourseDetail(courseId),
    enabled: Boolean(courseId),
  });

  const invalidateAll = () => {
    void queryClient.invalidateQueries({ queryKey: ['course-detail', courseId] });
    void queryClient.invalidateQueries({ queryKey: ['courses'] });
    void queryClient.invalidateQueries({ queryKey: ['dashboard'] });
  };

  const enrollMutation = useMutation({
    mutationFn: () => enrollInCourse(courseId),
    onSuccess: invalidateAll,
  });

  const unenrollMutation = useMutation({
    mutationFn: () => unenrollFromCourse(courseId),
    onSuccess: invalidateAll,
  });

  const progressMutation = useMutation({
    mutationFn: ({ lessonId, isCompleted }: { lessonId: string; isCompleted: boolean }) =>
      setLessonCompletion(courseId, lessonId, isCompleted),
    onSuccess: invalidateAll,
  });

  const addLessonMutation = useMutation({
    mutationFn: () =>
      addLessonToCourse(courseId, {
        title: lessonTitle.trim(),
        summary: lessonSummary.trim(),
        contentMarkdown: lessonContent.trim(),
        orderIndex: (data?.lessons.length ?? 0) + 1,
        estimatedMinutes: Number(lessonMinutes) || 20,
        isPublished: true,
      }),
    onSuccess: (created) => {
      setShowAddLesson(false);
      setLessonTitle('');
      setLessonSummary('');
      setLessonContent('');
      setSelectedLessonId(created.id);
      invalidateAll();
    },
  });

  if (isLoading) {
    return <LoadingSpinner label={isTa ? 'பாடநெறியை ஏற்றுகிறது...' : 'Loading course...'} />;
  }

  if (isError || !data) {
    return (
      <ErrorState
        title={isTa ? 'பாடநெறியை ஏற்ற முடியவில்லை' : 'Unable to load course'}
        message={extractApiErrorMessage(error, 'Course not found.')}
        onRetry={() => void refetch()}
      />
    );
  }

  const activeLesson: LessonItem | undefined =
    data.lessons.find((l) => l.id === selectedLessonId) ?? data.lessons[0];

  function handleAddLessonSubmit(event: FormEvent) {
    event.preventDefault();
    addLessonMutation.mutate();
  }

  return (
    <div className="space-y-6">
      <Link
        to="/courses"
        className="inline-flex items-center gap-1.5 text-xs font-semibold text-cl-secondary hover:text-cl-text"
      >
        <ArrowLeft className="h-3.5 w-3.5" />
        {isTa ? 'பாடநெறிகளுக்குத் திரும்பு' : 'Back to Courses'}
      </Link>

      {/* Course Header */}
      <Card className="border-[#8B5CF6]/30">
        <div className="flex flex-col justify-between gap-4 lg:flex-row lg:items-start">
          <div className="space-y-2">
            <div className="flex flex-wrap items-center gap-2">
              <span className="rounded-full bg-[#8B5CF6]/15 px-2.5 py-0.5 text-xs font-semibold text-[#8B5CF6]">
                {data.difficulty}
              </span>
              <span className="rounded-full bg-cl-bg px-2.5 py-0.5 text-xs text-cl-secondary">
                {data.category}
              </span>
              <span className="inline-flex items-center gap-1 text-xs text-cl-secondary">
                <Clock className="h-3.5 w-3.5 text-[#22C55E]" />
                {data.estimatedDurationMinutes}m
              </span>
            </div>

            <h1 className="text-2xl font-bold text-cl-text">{data.title}</h1>
            <p className="max-w-3xl text-sm leading-relaxed text-cl-secondary">{data.description}</p>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            {data.isEnrolled ? (
              <Button
                variant="secondary"
                size="sm"
                isLoading={unenrollMutation.isPending}
                onClick={() => unenrollMutation.mutate()}
              >
                {isTa ? 'பட்டியலிலிருந்து விலகு' : 'Unenroll'}
              </Button>
            ) : (
              <Button
                size="sm"
                isLoading={enrollMutation.isPending}
                onClick={() => enrollMutation.mutate()}
              >
                {isTa ? 'இந்த பாடநெறியில் சேர்' : 'Enroll Now'}
              </Button>
            )}

            {canManage && (
              <Button
                variant="secondary"
                size="sm"
                onClick={() => setShowAddLesson((prev) => !prev)}
              >
                <Plus className="h-4 w-4" />
                {isTa ? 'பாடம் சேர்' : 'Add Lesson'}
              </Button>
            )}
          </div>
        </div>

        {/* Progress Bar */}
        {data.isEnrolled && (
          <div className="mt-5 border-t border-cl pt-4">
            <div className="flex items-center justify-between text-xs">
              <span className="text-cl-secondary">
                {data.completedLessonsCount} / {data.totalLessonsCount}{' '}
                {isTa ? 'பாடங்கள் முடிந்தன' : 'lessons completed'}
              </span>
              <span className="font-bold text-[#22C55E]">{data.progressPercentage}%</span>
            </div>
            <div className="mt-2 h-2 w-full overflow-hidden rounded-full bg-cl-bg">
              <div
                className="h-full rounded-full bg-gradient-to-r from-[#8B5CF6] to-[#22C55E] transition-all"
                style={{ width: `${data.progressPercentage}%` }}
              />
            </div>
          </div>
        )}
      </Card>

      {/* Instructor Add Lesson Form */}
      {canManage && showAddLesson && (
        <Card className="border-[#8B5CF6]/40">
          <h2 className="text-base font-bold text-cl-text">
            {isTa ? 'புதிய பாடம் சேர்' : 'Add New Lesson'}
          </h2>
          {addLessonMutation.isError && (
            <div role="alert" className="mt-3 rounded-lg border border-red-500/30 bg-red-500/10 p-3 text-xs text-red-400">
              {extractApiErrorMessage(addLessonMutation.error, 'Unable to add lesson.')}
            </div>
          )}
          <form onSubmit={handleAddLessonSubmit} className="mt-4 space-y-4">
            <div className="grid gap-4 sm:grid-cols-2">
              <Input
                label={isTa ? 'பாடத் தலைப்பு' : 'Lesson Title'}
                name="lessonTitle"
                required
                value={lessonTitle}
                onChange={(e) => setLessonTitle(e.target.value)}
              />
              <Input
                label={isTa ? 'நேரம் (நிமிடங்கள்)' : 'Estimated Minutes'}
                name="lessonMinutes"
                type="number"
                min={1}
                max={600}
                required
                value={lessonMinutes}
                onChange={(e) => setLessonMinutes(Number(e.target.value))}
              />
            </div>
            <Input
              label={isTa ? 'சுருக்கம்' : 'Summary'}
              name="lessonSummary"
              required
              value={lessonSummary}
              onChange={(e) => setLessonSummary(e.target.value)}
            />
            <div className="space-y-1.5">
              <label htmlFor="lesson-md" className="block text-sm font-medium text-cl-text">
                {isTa ? 'பாட உள்ளடக்கம் (Markdown)' : 'Lesson Content (Markdown)'}
              </label>
              <textarea
                id="lesson-md"
                rows={5}
                required
                value={lessonContent}
                onChange={(e) => setLessonContent(e.target.value)}
                className="w-full rounded-lg border border-cl bg-cl-bg px-3.5 py-2.5 font-mono text-xs text-cl-text focus:outline-none focus:ring-2 focus:ring-[#8B5CF6]"
              />
            </div>
            <div className="flex justify-end gap-2">
              <Button type="button" variant="secondary" size="sm" onClick={() => setShowAddLesson(false)}>
                {isTa ? 'ரத்து செய்' : 'Cancel'}
              </Button>
              <Button type="submit" size="sm" isLoading={addLessonMutation.isPending}>
                {isTa ? 'பாடத்தைச் சேமி' : 'Save Lesson'}
              </Button>
            </div>
          </form>
        </Card>
      )}

      {/* Lessons List + Reader */}
      {data.lessons.length === 0 ? (
        <EmptyState
          title={isTa ? 'பாடங்கள் இன்னும் சேர்க்கப்படவில்லை' : 'No lessons published yet'}
          description={
            isTa
              ? 'இந்த பாடநெறியில் பாடங்கள் சேர்க்கப்பட்டவுடன் இங்கே தோன்றும்.'
              : 'Lessons for this course will appear here once published.'
          }
          icon={<BookOpen className="h-5 w-5" />}
        />
      ) : (
        <div className="grid gap-6 lg:grid-cols-3">
          {/* Ordered Lesson List */}
          <Card className="space-y-2">
            <h2 className="mb-3 text-sm font-bold text-cl-text">
              {isTa ? 'பாடப் பட்டியல்' : 'Curriculum'} ({data.lessons.length})
            </h2>
            {data.lessons.map((lesson) => {
              const isSelected = activeLesson?.id === lesson.id;
              return (
                <button
                  key={lesson.id}
                  type="button"
                  onClick={() => setSelectedLessonId(lesson.id)}
                  className={`flex w-full items-start gap-3 rounded-lg border p-3 text-left transition-colors cursor-pointer ${
                    isSelected
                      ? 'border-[#8B5CF6] bg-[#8B5CF6]/10'
                      : 'border-cl bg-cl-bg/60 hover:bg-cl-elevated'
                  }`}
                >
                  {lesson.isCompleted ? (
                    <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0 text-[#22C55E]" />
                  ) : (
                    <Circle className="mt-0.5 h-4 w-4 shrink-0 text-cl-secondary" />
                  )}
                  <div className="min-w-0 flex-1">
                    <p className="text-xs font-semibold text-cl-text">
                      {lesson.orderIndex}. {lesson.title}
                    </p>
                    <p className="mt-0.5 text-[11px] text-cl-secondary">{lesson.estimatedMinutes} min</p>
                  </div>
                </button>
              );
            })}
          </Card>

          {/* Active Lesson Reader */}
          {activeLesson && (
            <Card className="space-y-4 lg:col-span-2">
              <div className="flex flex-col justify-between gap-3 border-b border-cl pb-4 sm:flex-row sm:items-center">
                <div>
                  <p className="text-xs font-semibold text-[#8B5CF6]">
                    {isTa ? `பாடம் ${activeLesson.orderIndex}` : `Lesson ${activeLesson.orderIndex}`} ·{' '}
                    {activeLesson.estimatedMinutes}m
                  </p>
                  <h2 className="mt-1 text-xl font-bold text-cl-text">{activeLesson.title}</h2>
                  <p className="mt-1 text-xs text-cl-secondary">{activeLesson.summary}</p>
                </div>

                {data.isEnrolled && (
                  <Button
                    size="sm"
                    variant={activeLesson.isCompleted ? 'secondary' : 'primary'}
                    isLoading={progressMutation.isPending}
                    onClick={() =>
                      progressMutation.mutate({
                        lessonId: activeLesson.id,
                        isCompleted: !activeLesson.isCompleted,
                      })
                    }
                  >
                    <CheckCircle2 className="h-4 w-4" />
                    {activeLesson.isCompleted
                      ? isTa
                        ? 'முடிந்தது (மாற்று)'
                        : 'Completed'
                      : isTa
                        ? 'முடித்ததாகக் குறி'
                        : 'Mark Complete'}
                  </Button>
                )}
              </div>

              {progressMutation.isError && (
                <div role="alert" className="rounded-lg border border-red-500/30 bg-red-500/10 p-3 text-xs text-red-400">
                  {extractApiErrorMessage(progressMutation.error, 'Could not update progress.')}
                </div>
              )}

              <div className="whitespace-pre-wrap rounded-lg border border-cl bg-cl-bg/70 p-4 text-sm leading-relaxed text-cl-text">
                {activeLesson.contentMarkdown}
              </div>
            </Card>
          )}
        </div>
      )}
    </div>
  );
}
