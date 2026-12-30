import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  ArrowLeft,
  CheckCircle2,
  Clock,
  Flag,
  HelpCircle,
  Play,
  Terminal,
  Trophy,
} from 'lucide-react';
import { useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { SkeletonCard } from '../../../components/ui/FeedbackStates';
import { extractApiErrorMessage } from '../../../lib/apiClient';
import { completeLabTask, fetchLabDetail, startPracticeLab } from '../api/labsApi';
import { CyberRangeTerminal } from '../components/CyberRangeTerminal';

export function LabDetailPage() {
  const { labId = '' } = useParams();
  const queryClient = useQueryClient();

  const [flagInputs, setFlagInputs] = useState<Record<string, string>>({});
  const [revealedHints, setRevealedHints] = useState<Record<string, boolean>>({});
  const [taskErrors, setTaskErrors] = useState<Record<string, string>>({});
  const [statusMessage, setStatusMessage] = useState<string | null>(null);

  const labQuery = useQuery({
    queryKey: ['lab', labId],
    queryFn: () => fetchLabDetail(labId),
    enabled: Boolean(labId),
  });

  const startMutation = useMutation({
    mutationFn: () => startPracticeLab(labId),
    onSuccess: (updated) => {
      queryClient.setQueryData(['lab', labId], updated);
      queryClient.invalidateQueries({ queryKey: ['labs'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard'] });
      setStatusMessage('Lab session started. Complete each task below to earn points.');
    },
  });

  const completeTaskMutation = useMutation({
    mutationFn: ({ taskId, flag }: { taskId: string; flag?: string }) =>
      completeLabTask(labId, taskId, flag),
    onSuccess: (result, variables) => {
      setTaskErrors((prev) => {
        const next = { ...prev };
        delete next[variables.taskId];
        return next;
      });
      setStatusMessage(
        result.labCompleted
          ? `Lab completed! You earned ${result.earnedPoints}/${result.totalPoints} points.`
          : `Task verified (${result.completedTasksCount}/${result.totalTasksCount} tasks completed).`,
      );
      queryClient.invalidateQueries({ queryKey: ['lab', labId] });
      queryClient.invalidateQueries({ queryKey: ['labs'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard'] });
    },
    onError: (err, variables) => {
      setTaskErrors((prev) => ({
        ...prev,
        [variables.taskId]: extractApiErrorMessage(err),
      }));
    },
  });

  if (labQuery.isLoading) {
    return (
      <div className="space-y-4">
        <SkeletonCard />
        <SkeletonCard />
      </div>
    );
  }

  if (labQuery.isError || !labQuery.data) {
    return (
      <div className="rounded-xl border border-red-500/30 bg-red-500/10 p-6 text-center">
        <p className="text-sm text-red-300">Unable to load this practice lab.</p>
        <Link
          to="/labs"
          className="mt-3 inline-flex items-center gap-1.5 text-xs font-semibold text-[#8B5CF6] hover:underline"
        >
          <ArrowLeft className="h-4 w-4" /> Back to Practice Labs
        </Link>
      </div>
    );
  }

  const lab = labQuery.data;

  return (
    <div className="space-y-6">
      <Link
        to="/labs"
        className="inline-flex items-center gap-1.5 text-xs font-semibold text-cl-secondary hover:text-[#8B5CF6]"
      >
        <ArrowLeft className="h-4 w-4" /> Back to Practice Labs
      </Link>

      {/* Lab Header */}
      <div className="rounded-xl border border-cl bg-cl-card p-6">
        <div className="flex flex-col gap-4 lg:flex-row lg:items-start lg:justify-between">
          <div className="space-y-2">
            <div className="flex flex-wrap items-center gap-2">
              <span className="rounded-full bg-[#8B5CF6]/15 px-2.5 py-0.5 text-xs font-semibold text-[#8B5CF6]">
                {lab.category}
              </span>
              <span className="rounded-full bg-cl-elevated px-2.5 py-0.5 text-xs font-semibold text-cl-secondary">
                {lab.difficulty}
              </span>
              <span className="inline-flex items-center gap-1 text-xs text-cl-secondary">
                <Clock className="h-3.5 w-3.5" /> {lab.estimatedMinutes} min
              </span>
            </div>
            <h1 className="text-2xl font-bold text-cl-text">{lab.title}</h1>
            <p className="text-sm text-cl-secondary">{lab.summary}</p>
          </div>

          <div className="flex flex-col items-start gap-2 sm:items-end">
            <div className="inline-flex items-center gap-1.5 rounded-lg bg-[#22C55E]/15 px-3 py-1.5 text-sm font-bold text-[#22C55E]">
              <Trophy className="h-4 w-4" />
              {lab.earnedPoints} / {lab.totalPoints} pts
            </div>
            {!lab.isStarted && (
              <button
                type="button"
                disabled={startMutation.isPending}
                onClick={() => startMutation.mutate()}
                className="inline-flex items-center gap-2 rounded-lg bg-[#8B5CF6] px-4 py-2 text-sm font-semibold text-white hover:bg-[#7C3AED] disabled:opacity-60"
              >
                <Play className="h-4 w-4" />
                {startMutation.isPending ? 'Starting...' : 'Start Lab Session'}
              </button>
            )}
          </div>
        </div>

        {/* Progress Bar */}
        <div className="mt-5">
          <div className="mb-1.5 flex items-center justify-between text-xs">
            <span className="text-cl-secondary">
              {lab.completedTasksCount} of {lab.totalTasksCount} tasks verified
            </span>
            <span className="font-semibold text-cl-text">{lab.progressPercentage}%</span>
          </div>
          <div className="h-2.5 overflow-hidden rounded-full bg-cl-bg">
            <div
              className="h-full rounded-full bg-[#22C55E] transition-all"
              style={{ width: `${lab.progressPercentage}%` }}
            />
          </div>
        </div>
      </div>

      {statusMessage && (
        <div className="rounded-lg border border-[#22C55E]/30 bg-[#22C55E]/10 px-4 py-3 text-sm text-[#22C55E]">
          {statusMessage}
        </div>
      )}

      {/* Scenario Brief */}
      <div className="rounded-xl border border-cl bg-cl-card p-6">
        <div className="mb-3 flex items-center gap-2 text-sm font-semibold text-cl-text">
          <Terminal className="h-4 w-4 text-[#8B5CF6]" />
          Lab Scenario & Briefing
        </div>
        <pre className="whitespace-pre-wrap rounded-lg border border-cl bg-cl-bg p-4 font-mono text-xs leading-relaxed text-cl-text">
          {lab.scenarioMarkdown}
        </pre>
      </div>

      {/* Live Cyber Range Sandbox Terminal */}
      <CyberRangeTerminal labId={lab.id} />

      {/* Tasks */}
      <div className="space-y-4">
        <h2 className="text-lg font-bold text-cl-text">Lab Objectives</h2>
        {lab.tasks.map((task) => {
          const isSubmitting =
            completeTaskMutation.isPending && completeTaskMutation.variables?.taskId === task.id;
          const err = taskErrors[task.id];

          return (
            <div
              key={task.id}
              className={`rounded-xl border p-5 ${
                task.isCompleted
                  ? 'border-[#22C55E]/40 bg-[#22C55E]/5'
                  : 'border-cl bg-cl-card'
              }`}
            >
              <div className="flex flex-wrap items-start justify-between gap-2">
                <div className="flex items-start gap-3">
                  <div
                    className={`mt-0.5 flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-xs font-bold ${
                      task.isCompleted
                        ? 'bg-[#22C55E] text-white'
                        : 'bg-[#8B5CF6]/20 text-[#8B5CF6]'
                    }`}
                  >
                    {task.isCompleted ? <CheckCircle2 className="h-4 w-4" /> : task.orderIndex}
                  </div>
                  <div>
                    <h3 className="text-base font-semibold text-cl-text">{task.title}</h3>
                    <p className="mt-1 text-sm text-cl-secondary">{task.instructions}</p>
                  </div>
                </div>
                <span className="rounded-full bg-cl-elevated px-2.5 py-0.5 text-xs font-semibold text-[#22C55E]">
                  +{task.points} pts
                </span>
              </div>

              {task.hint && (
                <div className="mt-3">
                  <button
                    type="button"
                    onClick={() =>
                      setRevealedHints((prev) => ({ ...prev, [task.id]: !prev[task.id] }))
                    }
                    className="inline-flex items-center gap-1 text-xs font-medium text-[#8B5CF6] hover:underline"
                  >
                    <HelpCircle className="h-3.5 w-3.5" />
                    {revealedHints[task.id] ? 'Hide Hint' : 'Show Hint'}
                  </button>
                  {revealedHints[task.id] && (
                    <p className="mt-1.5 rounded-lg border border-[#8B5CF6]/30 bg-[#8B5CF6]/10 px-3 py-2 text-xs text-cl-text">
                      {task.hint}
                    </p>
                  )}
                </div>
              )}

              {!task.isCompleted && (
                <div className="mt-4 flex flex-col gap-2 sm:flex-row sm:items-center">
                  {task.requiresFlag && (
                    <div className="relative flex-1">
                      <Flag className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-cl-secondary" />
                      <input
                        type="text"
                        value={flagInputs[task.id] ?? ''}
                        onChange={(e) =>
                          setFlagInputs((prev) => ({ ...prev, [task.id]: e.target.value }))
                        }
                        placeholder="Enter flag e.g. CYBERLAB{...}"
                        className="w-full rounded-lg border border-cl bg-cl-bg py-2 pl-9 pr-3 font-mono text-xs text-cl-text placeholder:text-cl-secondary focus:border-[#8B5CF6] focus:outline-none"
                      />
                    </div>
                  )}

                  <button
                    type="button"
                    disabled={isSubmitting || (task.requiresFlag && !(flagInputs[task.id] ?? '').trim())}
                    onClick={() =>
                      completeTaskMutation.mutate({
                        taskId: task.id,
                        flag: task.requiresFlag ? flagInputs[task.id] : undefined,
                      })
                    }
                    className="rounded-lg bg-[#8B5CF6] px-4 py-2 text-xs font-semibold text-white hover:bg-[#7C3AED] disabled:opacity-50"
                  >
                    {isSubmitting
                      ? 'Verifying...'
                      : task.requiresFlag
                        ? 'Submit Flag'
                        : 'Mark Objective Complete'}
                  </button>
                </div>
              )}

              {err && <p className="mt-2 text-xs font-medium text-red-400">{err}</p>}
            </div>
          );
        })}
      </div>
    </div>
  );
}
