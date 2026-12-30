import { useQuery } from '@tanstack/react-query';
import { CheckCircle2, Clock, Flag, Search, Terminal, Trophy } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { SkeletonCard } from '../../../components/ui/FeedbackStates';
import { fetchLabsCatalog } from '../api/labsApi';

const DIFFICULTIES = ['All', 'Beginner', 'Intermediate', 'Advanced'] as const;

export function LabsCatalogPage() {
  const [search, setSearch] = useState('');
  const [difficulty, setDifficulty] = useState<string>('All');

  const labsQuery = useQuery({
    queryKey: ['labs', search, difficulty],
    queryFn: () =>
      fetchLabsCatalog({
        search: search.trim() || undefined,
        difficulty: difficulty === 'All' ? undefined : difficulty,
      }),
  });

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold text-cl-text">Virtual Practice Labs</h1>
          <p className="mt-1 text-sm text-cl-secondary">
            Hands-on defensive and offensive cybersecurity scenarios with server-verified flags.
          </p>
        </div>
      </div>

      {/* Filters */}
      <div className="flex flex-col gap-3 rounded-xl border border-cl bg-cl-card p-4 sm:flex-row sm:items-center">
        <div className="relative flex-1">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-cl-secondary" />
          <input
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Search labs by title, topic, or category..."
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

      {labsQuery.isLoading ? (
        <div className="grid gap-5 md:grid-cols-2 xl:grid-cols-3">
          <SkeletonCard />
          <SkeletonCard />
          <SkeletonCard />
        </div>
      ) : labsQuery.isError ? (
        <div className="rounded-xl border border-red-500/30 bg-red-500/10 p-6 text-center">
          <p className="text-sm font-medium text-red-300">Unable to load practice labs.</p>
          <button
            type="button"
            onClick={() => labsQuery.refetch()}
            className="mt-3 rounded-lg bg-[#8B5CF6] px-4 py-2 text-xs font-semibold text-white hover:bg-[#7C3AED]"
          >
            Retry
          </button>
        </div>
      ) : !labsQuery.data || labsQuery.data.length === 0 ? (
        <div className="rounded-xl border border-cl bg-cl-card p-10 text-center">
          <Terminal className="mx-auto h-10 w-10 text-cl-secondary" />
          <p className="mt-3 text-base font-semibold text-cl-text">No practice labs found</p>
          <p className="mt-1 text-sm text-cl-secondary">
            Try clearing your search filter or check back once instructors publish new labs.
          </p>
        </div>
      ) : (
        <div className="grid gap-5 md:grid-cols-2 xl:grid-cols-3">
          {labsQuery.data.map((lab) => (
            <Link
              key={lab.id}
              to={`/labs/${lab.id}`}
              className="group flex flex-col justify-between rounded-xl border border-cl bg-cl-card p-5 transition-all hover:border-[#8B5CF6]/60 hover:shadow-lg"
            >
              <div>
                <div className="flex items-center justify-between gap-2">
                  <span className="rounded-full bg-[#8B5CF6]/15 px-2.5 py-0.5 text-[11px] font-semibold text-[#8B5CF6]">
                    {lab.category}
                  </span>
                  <span
                    className={`rounded-full px-2.5 py-0.5 text-[11px] font-semibold ${
                      lab.isCompleted
                        ? 'bg-[#22C55E]/15 text-[#22C55E]'
                        : lab.isStarted
                          ? 'bg-amber-500/15 text-amber-400'
                          : 'bg-cl-elevated text-cl-secondary'
                    }`}
                  >
                    {lab.isCompleted ? 'Completed' : lab.isStarted ? 'In Progress' : lab.difficulty}
                  </span>
                </div>

                <h2 className="mt-3 text-lg font-bold text-cl-text group-hover:text-[#8B5CF6]">
                  {lab.title}
                </h2>
                <p className="mt-1.5 line-clamp-3 text-sm text-cl-secondary">{lab.summary}</p>
              </div>

              <div className="mt-5 space-y-3 border-t border-cl pt-4">
                <div className="flex items-center justify-between text-xs text-cl-secondary">
                  <span className="inline-flex items-center gap-1">
                    <Clock className="h-3.5 w-3.5" />
                    {lab.estimatedMinutes} min
                  </span>
                  <span className="inline-flex items-center gap-1">
                    <Flag className="h-3.5 w-3.5" />
                    {lab.taskCount} tasks
                  </span>
                  <span className="inline-flex items-center gap-1 text-[#22C55E]">
                    <Trophy className="h-3.5 w-3.5" />
                    {lab.totalPoints} pts
                  </span>
                </div>

                <div>
                  <div className="mb-1 flex items-center justify-between text-xs">
                    <span className="text-cl-secondary">
                      {lab.completedTasksCount}/{lab.taskCount} tasks completed
                    </span>
                    <span className="font-semibold text-cl-text">{lab.progressPercentage}%</span>
                  </div>
                  <div className="h-2 overflow-hidden rounded-full bg-cl-bg">
                    <div
                      className="h-full rounded-full bg-[#22C55E] transition-all"
                      style={{ width: `${lab.progressPercentage}%` }}
                    />
                  </div>
                </div>

                <div className="flex items-center justify-end text-xs font-semibold text-[#8B5CF6]">
                  {lab.isCompleted ? (
                    <span className="inline-flex items-center gap-1 text-[#22C55E]">
                      <CheckCircle2 className="h-4 w-4" /> Review Lab
                    </span>
                  ) : lab.isStarted ? (
                    'Continue Lab →'
                  ) : (
                    'Launch Lab →'
                  )}
                </div>
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}
