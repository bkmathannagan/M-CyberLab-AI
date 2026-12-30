import { useQuery } from '@tanstack/react-query';
import { Award, CheckCircle2, ClipboardCheck, Clock, HelpCircle, Search } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { SkeletonCard } from '../../../components/ui/FeedbackStates';
import { fetchQuizzesCatalog } from '../api/quizzesApi';

const DIFFICULTIES = ['All', 'Beginner', 'Intermediate', 'Advanced'] as const;

export function QuizzesCatalogPage() {
  const [search, setSearch] = useState('');
  const [difficulty, setDifficulty] = useState<string>('All');

  const quizzesQuery = useQuery({
    queryKey: ['quizzes', search, difficulty],
    queryFn: () =>
      fetchQuizzesCatalog({
        search: search.trim() || undefined,
        difficulty: difficulty === 'All' ? undefined : difficulty,
      }),
  });

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-cl-text">Quizzes & Assessments</h1>
        <p className="mt-1 text-sm text-cl-secondary">
          Validate your cybersecurity mastery with graded assessments and instant answer explanations.
        </p>
      </div>

      {/* Filters */}
      <div className="flex flex-col gap-3 rounded-xl border border-cl bg-cl-card p-4 sm:flex-row sm:items-center">
        <div className="relative flex-1">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-cl-secondary" />
          <input
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Search quizzes by title or category..."
            className="w-full rounded-lg border border-cl bg-cl-bg py-2 pl-9 pr-3 text-sm text-cl-text placeholder:text-cl-secondary focus:border-[#8B5CF6] focus:outline-none"
          />
        </div>
        <div className="flex flex-wrap gap-1.5">
          {DIFFICULTIES.map((level) => (
            <button
              key={level}
              type="button"
              onClick={() => setDifficulty(level)}
              className={`rounded-lg px-3 py-1.5 text-xs font-semibold transition-colors ${
                difficulty === level
                  ? 'bg-[#8B5CF6] text-white'
                  : 'bg-cl-bg text-cl-secondary hover:text-cl-text'
              }`}
            >
              {level}
            </button>
          ))}
        </div>
      </div>

      {quizzesQuery.isLoading ? (
        <div className="grid gap-5 md:grid-cols-2 xl:grid-cols-3">
          <SkeletonCard />
          <SkeletonCard />
          <SkeletonCard />
        </div>
      ) : quizzesQuery.isError ? (
        <div className="rounded-xl border border-red-500/30 bg-red-500/10 p-6 text-center">
          <p className="text-sm font-medium text-red-300">Unable to load quizzes.</p>
          <button
            type="button"
            onClick={() => quizzesQuery.refetch()}
            className="mt-3 rounded-lg bg-[#8B5CF6] px-4 py-2 text-xs font-semibold text-white hover:bg-[#7C3AED]"
          >
            Retry
          </button>
        </div>
      ) : !quizzesQuery.data || quizzesQuery.data.length === 0 ? (
        <div className="rounded-xl border border-cl bg-cl-card p-10 text-center">
          <ClipboardCheck className="mx-auto h-10 w-10 text-cl-secondary" />
          <p className="mt-3 text-base font-semibold text-cl-text">No quizzes found</p>
          <p className="mt-1 text-sm text-cl-secondary">
            Try clearing your search filter or check back later.
          </p>
        </div>
      ) : (
        <div className="grid gap-5 md:grid-cols-2 xl:grid-cols-3">
          {quizzesQuery.data.map((quiz) => (
            <Link
              key={quiz.id}
              to={`/quizzes/${quiz.id}`}
              className="group flex flex-col justify-between rounded-xl border border-cl bg-cl-card p-5 transition-all hover:border-[#8B5CF6]/60 hover:shadow-lg"
            >
              <div>
                <div className="flex items-center justify-between gap-2">
                  <span className="rounded-full bg-[#8B5CF6]/15 px-2.5 py-0.5 text-[11px] font-semibold text-[#8B5CF6]">
                    {quiz.category}
                  </span>
                  <span
                    className={`rounded-full px-2.5 py-0.5 text-[11px] font-semibold ${
                      quiz.hasPassed
                        ? 'bg-[#22C55E]/15 text-[#22C55E]'
                        : 'bg-cl-elevated text-cl-secondary'
                    }`}
                  >
                    {quiz.hasPassed ? 'Passed' : quiz.difficulty}
                  </span>
                </div>

                <h2 className="mt-3 text-lg font-bold text-cl-text group-hover:text-[#8B5CF6]">
                  {quiz.title}
                </h2>
                <p className="mt-1.5 line-clamp-3 text-sm text-cl-secondary">{quiz.description}</p>
              </div>

              <div className="mt-5 space-y-3 border-t border-cl pt-4">
                <div className="flex items-center justify-between text-xs text-cl-secondary">
                  <span className="inline-flex items-center gap-1">
                    <HelpCircle className="h-3.5 w-3.5" />
                    {quiz.questionCount} questions
                  </span>
                  <span className="inline-flex items-center gap-1">
                    <Clock className="h-3.5 w-3.5" />
                    {quiz.timeLimitMinutes} min
                  </span>
                  <span className="inline-flex items-center gap-1">
                    <Award className="h-3.5 w-3.5" />
                    Pass {quiz.passingScorePercentage}%
                  </span>
                </div>

                <div className="flex items-center justify-between text-xs">
                  <span className="text-cl-secondary">
                    {quiz.attemptsCount > 0 && quiz.bestScorePercentage !== null && quiz.bestScorePercentage !== undefined
                      ? `Best: ${Math.round(quiz.bestScorePercentage)}% (${quiz.attemptsCount} ${
                          quiz.attemptsCount === 1 ? 'attempt' : 'attempts'
                        })`
                      : 'Not attempted yet'}
                  </span>
                  <span className="inline-flex items-center gap-1 font-semibold text-[#8B5CF6]">
                    {quiz.hasPassed ? (
                      <>
                        <CheckCircle2 className="h-4 w-4 text-[#22C55E]" /> Retake
                      </>
                    ) : (
                      'Start Quiz →'
                    )}
                  </span>
                </div>
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}
