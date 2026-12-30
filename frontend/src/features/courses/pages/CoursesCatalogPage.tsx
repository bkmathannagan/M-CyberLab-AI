import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { BookOpen, Clock, Plus, Search, Sparkles } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../../../app/providers/AuthProvider';
import { useI18n } from '../../../app/providers/I18nProvider';
import { Button } from '../../../components/ui/Button';
import { Card } from '../../../components/ui/Card';
import { EmptyState, ErrorState, SkeletonCard } from '../../../components/ui/FeedbackStates';
import { Input } from '../../../components/ui/Input';
import { extractApiErrorMessage } from '../../../lib/apiClient';
import {
  createCourse,
  enrollInCourse,
  fetchCoursesCatalog,
  type CreateCoursePayload,
} from '../api/coursesApi';

const DIFFICULTIES = ['All', 'Beginner', 'Intermediate', 'Advanced'] as const;

export function CoursesCatalogPage() {
  const { hasAnyRole } = useAuth();
  const { language } = useI18n();
  const isTa = language === 'ta';
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const canManageCourses = hasAnyRole(['SuperAdmin', 'Admin', 'Instructor']);

  const [search, setSearch] = useState('');
  const [difficulty, setDifficulty] = useState<string>('All');
  const [showCreateForm, setShowCreateForm] = useState(false);

  const [title, setTitle] = useState('');
  const [summary, setSummary] = useState('');
  const [description, setDescription] = useState('');
  const [category, setCategory] = useState('Network Security');
  const [newDifficulty, setNewDifficulty] = useState<'Beginner' | 'Intermediate' | 'Advanced'>('Beginner');
  const [duration, setDuration] = useState(60);

  const { data, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['courses', search, difficulty, canManageCourses],
    queryFn: () =>
      fetchCoursesCatalog({
        search: search.trim() || undefined,
        difficulty: difficulty === 'All' ? undefined : difficulty,
        includeUnpublished: canManageCourses,
      }),
  });

  const enrollMutation = useMutation({
    mutationFn: (courseId: string) => enrollInCourse(courseId),
    onSuccess: (_, courseId) => {
      void queryClient.invalidateQueries({ queryKey: ['courses'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard'] });
      navigate(`/courses/${courseId}`);
    },
  });

  const createMutation = useMutation({
    mutationFn: (payload: CreateCoursePayload) => createCourse(payload),
    onSuccess: (created) => {
      setShowCreateForm(false);
      setTitle('');
      setSummary('');
      setDescription('');
      void queryClient.invalidateQueries({ queryKey: ['courses'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard'] });
      navigate(`/courses/${created.id}`);
    },
  });

  function handleCreateSubmit(event: FormEvent) {
    event.preventDefault();
    createMutation.mutate({
      title: title.trim(),
      summary: summary.trim(),
      description: description.trim(),
      category: category.trim(),
      difficulty: newDifficulty,
      estimatedDurationMinutes: Number(duration) || 60,
      isPublished: true,
    });
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div>
          <h1 className="text-2xl font-bold text-cl-text">
            {isTa ? 'சைபர் பாதுகாப்பு பாடநெறிகள்' : 'Cybersecurity Courses'}
          </h1>
          <p className="mt-1 text-sm text-cl-secondary">
            {isTa
              ? 'கட்டமைக்கப்பட்ட பாடநெறிகளில் சேர்ந்து நேரடி முன்னேற்றத்தைக் கண்காணிக்கவும்.'
              : 'Enroll in structured security tracks and track live lesson mastery.'}
          </p>
        </div>

        {canManageCourses && (
          <Button size="sm" onClick={() => setShowCreateForm((prev) => !prev)}>
            <Plus className="h-4 w-4" />
            {isTa ? 'புதிய பாடநெறி' : 'Create Course'}
          </Button>
        )}
      </div>

      {/* Instructor / Admin Course Creation Panel */}
      {canManageCourses && showCreateForm && (
        <Card className="border-[#8B5CF6]/40">
          <h2 className="text-base font-bold text-cl-text">
            {isTa ? 'புதிய பாடநெறியை உருவாக்கு' : 'Create New Course'}
          </h2>

          {createMutation.isError && (
            <div role="alert" className="mt-3 rounded-lg border border-red-500/30 bg-red-500/10 p-3 text-xs text-red-400">
              {extractApiErrorMessage(createMutation.error, 'Unable to create course.')}
            </div>
          )}

          <form onSubmit={handleCreateSubmit} className="mt-4 space-y-4">
            <div className="grid gap-4 sm:grid-cols-2">
              <Input
                label={isTa ? 'பாடநெறி தலைப்பு' : 'Course Title'}
                name="title"
                required
                value={title}
                onChange={(e) => setTitle(e.target.value)}
                placeholder="Incident Response & Threat Hunting"
              />
              <Input
                label={isTa ? 'பிரிவு' : 'Category'}
                name="category"
                required
                value={category}
                onChange={(e) => setCategory(e.target.value)}
                placeholder="Defensive Operations"
              />
            </div>

            <Input
              label={isTa ? 'சுருக்கம்' : 'Summary'}
              name="summary"
              required
              value={summary}
              onChange={(e) => setSummary(e.target.value)}
              placeholder="Short overview shown on catalog cards."
            />

            <div className="space-y-1.5">
              <label htmlFor="course-desc" className="block text-sm font-medium text-cl-text">
                {isTa ? 'விரிவான விளக்கம்' : 'Description'}
              </label>
              <textarea
                id="course-desc"
                rows={3}
                required
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                className="w-full rounded-lg border border-cl bg-cl-bg px-3.5 py-2.5 text-sm text-cl-text focus:outline-none focus:ring-2 focus:ring-[#8B5CF6]"
              />
            </div>

            <div className="grid gap-4 sm:grid-cols-2">
              <div className="space-y-1.5">
                <label htmlFor="course-diff" className="block text-sm font-medium text-cl-text">
                  {isTa ? 'நிலை' : 'Difficulty'}
                </label>
                <select
                  id="course-diff"
                  value={newDifficulty}
                  onChange={(e) => setNewDifficulty(e.target.value as 'Beginner' | 'Intermediate' | 'Advanced')}
                  className="w-full rounded-lg border border-cl bg-cl-bg px-3.5 py-2.5 text-sm text-cl-text focus:outline-none focus:ring-2 focus:ring-[#8B5CF6]"
                >
                  <option value="Beginner">Beginner</option>
                  <option value="Intermediate">Intermediate</option>
                  <option value="Advanced">Advanced</option>
                </select>
              </div>
              <Input
                label={isTa ? 'கால அளவு (நிமிடங்கள்)' : 'Estimated Duration (minutes)'}
                name="duration"
                type="number"
                min={5}
                max={10000}
                required
                value={duration}
                onChange={(e) => setDuration(Number(e.target.value))}
              />
            </div>

            <div className="flex justify-end gap-2">
              <Button type="button" variant="secondary" size="sm" onClick={() => setShowCreateForm(false)}>
                {isTa ? 'ரத்து செய்' : 'Cancel'}
              </Button>
              <Button type="submit" size="sm" isLoading={createMutation.isPending}>
                {isTa ? 'உருவாக்கு' : 'Publish Course'}
              </Button>
            </div>
          </form>
        </Card>
      )}

      {/* Search & Difficulty Filter */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="relative flex-1 sm:max-w-sm">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-cl-secondary" />
          <input
            type="search"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder={isTa ? 'பாடநெறிகளைத் தேடு...' : 'Search courses...'}
            className="w-full rounded-lg border border-cl bg-cl-card py-2 pl-9 pr-3 text-sm text-cl-text placeholder:text-cl-secondary focus:outline-none focus:ring-2 focus:ring-[#8B5CF6]"
          />
        </div>

        <div className="flex flex-wrap gap-2">
          {DIFFICULTIES.map((level) => (
            <button
              key={level}
              type="button"
              onClick={() => setDifficulty(level)}
              className={`rounded-lg px-3 py-1.5 text-xs font-semibold transition-colors cursor-pointer ${
                difficulty === level
                  ? 'bg-[#8B5CF6] text-white'
                  : 'border border-cl bg-cl-card text-cl-secondary hover:text-cl-text'
              }`}
            >
              {level}
            </button>
          ))}
        </div>
      </div>

      {/* Catalog Grid */}
      {isLoading ? (
        <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          <SkeletonCard className="h-56" />
          <SkeletonCard className="h-56" />
          <SkeletonCard className="h-56" />
        </div>
      ) : isError ? (
        <ErrorState
          title={isTa ? 'பாடநெறிகளை ஏற்ற முடியவில்லை' : 'Unable to load courses'}
          message={extractApiErrorMessage(error, 'Failed to fetch course catalog.')}
          onRetry={() => void refetch()}
        />
      ) : !data || data.length === 0 ? (
        <EmptyState
          title={isTa ? 'பாடநெறிகள் எதுவும் இல்லை' : 'No matching courses found'}
          description={
            isTa
              ? 'வேறு தேடல் சொற்கள் அல்லது நிலையை முயற்சிக்கவும்.'
              : 'Try adjusting your search query or difficulty filter.'
          }
          icon={<BookOpen className="h-5 w-5" />}
        />
      ) : (
        <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          {data.map((course) => (
            <Card key={course.id} className="flex flex-col justify-between gap-4">
              <div>
                <div className="flex items-center justify-between gap-2">
                  <span className="rounded-full bg-[#8B5CF6]/15 px-2.5 py-0.5 text-[11px] font-semibold text-[#8B5CF6]">
                    {course.difficulty}
                  </span>
                  <span className="text-[11px] font-medium text-cl-secondary">{course.category}</span>
                </div>

                <Link
                  to={`/courses/${course.id}`}
                  className="mt-3 block text-base font-bold text-cl-text hover:text-[#8B5CF6]"
                >
                  {course.title}
                </Link>
                <p className="mt-1.5 line-clamp-2 text-xs leading-relaxed text-cl-secondary">
                  {course.summary}
                </p>

                <div className="mt-4 flex items-center gap-4 text-xs text-cl-secondary">
                  <span className="inline-flex items-center gap-1">
                    <BookOpen className="h-3.5 w-3.5 text-[#8B5CF6]" />
                    {course.lessonCount} {isTa ? 'பாடங்கள்' : 'lessons'}
                  </span>
                  <span className="inline-flex items-center gap-1">
                    <Clock className="h-3.5 w-3.5 text-[#22C55E]" />
                    {course.estimatedDurationMinutes}m
                  </span>
                </div>

                {course.isEnrolled && (
                  <div className="mt-4">
                    <div className="flex justify-between text-[11px]">
                      <span className="text-cl-secondary">
                        {course.completedLessonsCount}/{course.lessonCount}{' '}
                        {isTa ? 'முடிந்தது' : 'completed'}
                      </span>
                      <span className="font-bold text-[#22C55E]">{course.progressPercentage}%</span>
                    </div>
                    <div className="mt-1.5 h-1.5 w-full overflow-hidden rounded-full bg-cl-bg">
                      <div
                        className="h-full rounded-full bg-[#22C55E]"
                        style={{ width: `${course.progressPercentage}%` }}
                      />
                    </div>
                  </div>
                )}
              </div>

              <div className="flex items-center gap-2 pt-2">
                {course.isEnrolled ? (
                  <Link to={`/courses/${course.id}`} className="w-full">
                    <Button variant="secondary" size="sm" className="w-full">
                      {isTa ? 'தொடர்ந்து படி' : 'Continue Learning'}
                    </Button>
                  </Link>
                ) : (
                  <>
                    <Button
                      size="sm"
                      className="flex-1"
                      isLoading={enrollMutation.isPending && enrollMutation.variables === course.id}
                      onClick={() => enrollMutation.mutate(course.id)}
                    >
                      <Sparkles className="h-3.5 w-3.5" />
                      {isTa ? 'சேர்' : 'Enroll'}
                    </Button>
                    <Link to={`/courses/${course.id}`}>
                      <Button variant="secondary" size="sm">
                        {isTa ? 'பார்' : 'View'}
                      </Button>
                    </Link>
                  </>
                )}
              </div>
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
