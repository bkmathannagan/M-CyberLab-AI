import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  ArrowLeft,
  Award,
  CheckCircle2,
  Clock,
  RotateCcw,
  XCircle,
} from 'lucide-react';
import { useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { SkeletonCard } from '../../../components/ui/FeedbackStates';
import { extractApiErrorMessage } from '../../../lib/apiClient';
import {
  fetchQuizDetail,
  submitQuizAttempt,
  type QuizAttemptResult,
} from '../api/quizzesApi';

type OptionKey = 'A' | 'B' | 'C' | 'D';

export function QuizDetailPage() {
  const { quizId = '' } = useParams();
  const queryClient = useQueryClient();

  const [selectedAnswers, setSelectedAnswers] = useState<Record<string, OptionKey>>({});
  const [result, setResult] = useState<QuizAttemptResult | null>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);

  const quizQuery = useQuery({
    queryKey: ['quiz', quizId],
    queryFn: () => fetchQuizDetail(quizId),
    enabled: Boolean(quizId),
  });

  const submitMutation = useMutation({
    mutationFn: () => {
      const answers = Object.entries(selectedAnswers).map(([questionId, selectedOption]) => ({
        questionId,
        selectedOption,
      }));
      return submitQuizAttempt(quizId, answers);
    },
    onSuccess: (attemptResult) => {
      setSubmitError(null);
      setResult(attemptResult);
      queryClient.invalidateQueries({ queryKey: ['quiz', quizId] });
      queryClient.invalidateQueries({ queryKey: ['quizzes'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard'] });
    },
    onError: (err) => {
      setSubmitError(extractApiErrorMessage(err));
    },
  });

  if (quizQuery.isLoading) {
    return (
      <div className="space-y-4">
        <SkeletonCard />
        <SkeletonCard />
      </div>
    );
  }

  if (quizQuery.isError || !quizQuery.data) {
    return (
      <div className="rounded-xl border border-red-500/30 bg-red-500/10 p-6 text-center">
        <p className="text-sm text-red-300">Unable to load this quiz.</p>
        <Link
          to="/quizzes"
          className="mt-3 inline-flex items-center gap-1.5 text-xs font-semibold text-[#8B5CF6] hover:underline"
        >
          <ArrowLeft className="h-4 w-4" /> Back to Quizzes
        </Link>
      </div>
    );
  }

  const quiz = quizQuery.data;
  const allAnswered =
    quiz.questions.length > 0 && quiz.questions.every((q) => Boolean(selectedAnswers[q.id]));

  const reviewByQuestionId = new Map(result?.review.map((r) => [r.questionId, r]) ?? []);

  return (
    <div className="space-y-6">
      <Link
        to="/quizzes"
        className="inline-flex items-center gap-1.5 text-xs font-semibold text-cl-secondary hover:text-[#8B5CF6]"
      >
        <ArrowLeft className="h-4 w-4" /> Back to Quizzes
      </Link>

      {/* Header */}
      <div className="rounded-xl border border-cl bg-cl-card p-6">
        <div className="flex flex-wrap items-center gap-2">
          <span className="rounded-full bg-[#8B5CF6]/15 px-2.5 py-0.5 text-xs font-semibold text-[#8B5CF6]">
            {quiz.category}
          </span>
          <span className="rounded-full bg-cl-elevated px-2.5 py-0.5 text-xs font-semibold text-cl-secondary">
            {quiz.difficulty}
          </span>
          <span className="inline-flex items-center gap-1 text-xs text-cl-secondary">
            <Clock className="h-3.5 w-3.5" /> {quiz.timeLimitMinutes} min
          </span>
          <span className="inline-flex items-center gap-1 text-xs text-cl-secondary">
            <Award className="h-3.5 w-3.5" /> Pass {quiz.passingScorePercentage}%
          </span>
        </div>
        <h1 className="mt-2 text-2xl font-bold text-cl-text">{quiz.title}</h1>
        <p className="mt-1 text-sm text-cl-secondary">{quiz.description}</p>
      </div>

      {/* Graded Result Banner */}
      {result && (
        <div
          className={`flex flex-col gap-3 rounded-xl border p-5 sm:flex-row sm:items-center sm:justify-between ${
            result.passed
              ? 'border-[#22C55E]/40 bg-[#22C55E]/10'
              : 'border-amber-500/40 bg-amber-500/10'
          }`}
        >
          <div>
            <p
              className={`text-base font-bold ${
                result.passed ? 'text-[#22C55E]' : 'text-amber-400'
              }`}
            >
              {result.passed ? 'Assessment Passed!' : 'Keep Practicing — Review & Retake'}
            </p>
            <p className="mt-0.5 text-sm text-cl-text">
              You scored <strong>{Math.round(result.scorePercentage)}%</strong> ({result.correctAnswers}{' '}
              of {result.totalQuestions} correct).
            </p>
          </div>
          <button
            type="button"
            onClick={() => {
              setResult(null);
              setSelectedAnswers({});
            }}
            className="inline-flex items-center gap-1.5 rounded-lg bg-[#8B5CF6] px-4 py-2 text-xs font-semibold text-white hover:bg-[#7C3AED]"
          >
            <RotateCcw className="h-3.5 w-3.5" /> Retake Quiz
          </button>
        </div>
      )}

      {/* Questions */}
      <div className="space-y-4">
        {quiz.questions.map((q) => {
          const options: Array<{ key: OptionKey; text: string }> = [
            { key: 'A', text: q.optionA },
            { key: 'B', text: q.optionB },
            { key: 'C', text: q.optionC },
            { key: 'D', text: q.optionD },
          ];
          const review = reviewByQuestionId.get(q.id);

          return (
            <div key={q.id} className="rounded-xl border border-cl bg-cl-card p-5">
              <p className="text-sm font-semibold text-cl-text">
                <span className="mr-2 text-[#8B5CF6]">Q{q.orderIndex}.</span>
                {q.prompt}
              </p>

              <div className="mt-4 grid gap-2.5">
                {options.map((opt) => {
                  const isSelected = selectedAnswers[q.id] === opt.key;
                  const isCorrectOpt = review?.correctOption === opt.key;
                  const isWrongSelected = review && isSelected && !review.isCorrect;

                  let styleClass =
                    'border-cl bg-cl-bg text-cl-text hover:border-[#8B5CF6]/60';
                  if (review) {
                    if (isCorrectOpt) {
                      styleClass = 'border-[#22C55E] bg-[#22C55E]/15 text-cl-text';
                    } else if (isWrongSelected) {
                      styleClass = 'border-red-500 bg-red-500/15 text-cl-text';
                    }
                  } else if (isSelected) {
                    styleClass = 'border-[#8B5CF6] bg-[#8B5CF6]/15 text-cl-text';
                  }

                  return (
                    <button
                      key={opt.key}
                      type="button"
                      disabled={Boolean(result)}
                      onClick={() =>
                        setSelectedAnswers((prev) => ({ ...prev, [q.id]: opt.key }))
                      }
                      className={`flex items-center justify-between rounded-lg border px-4 py-3 text-left text-sm transition-colors ${styleClass}`}
                    >
                      <span>
                        <strong className="mr-2">{opt.key}.</strong>
                        {opt.text}
                      </span>
                      {review && isCorrectOpt && (
                        <CheckCircle2 className="h-4 w-4 shrink-0 text-[#22C55E]" />
                      )}
                      {review && isWrongSelected && (
                        <XCircle className="h-4 w-4 shrink-0 text-red-400" />
                      )}
                    </button>
                  );
                })}
              </div>

              {review && review.explanation && (
                <p className="mt-3 rounded-lg border border-cl bg-cl-bg px-3 py-2 text-xs text-cl-secondary">
                  <strong className="text-cl-text">Explanation:</strong> {review.explanation}
                </p>
              )}
            </div>
          );
        })}
      </div>

      {submitError && (
        <div className="rounded-lg border border-red-500/30 bg-red-500/10 px-4 py-3 text-sm text-red-300">
          {submitError}
        </div>
      )}

      {!result && (
        <div className="flex items-center justify-between rounded-xl border border-cl bg-cl-card p-4">
          <p className="text-xs text-cl-secondary">
            Answered {Object.keys(selectedAnswers).length} of {quiz.questions.length} questions
          </p>
          <button
            type="button"
            disabled={!allAnswered || submitMutation.isPending}
            onClick={() => submitMutation.mutate()}
            className="rounded-lg bg-[#8B5CF6] px-5 py-2.5 text-sm font-semibold text-white hover:bg-[#7C3AED] disabled:opacity-50"
          >
            {submitMutation.isPending ? 'Grading...' : 'Submit Quiz'}
          </button>
        </div>
      )}

      {/* Recent Attempts */}
      {quiz.recentAttempts.length > 0 && (
        <div className="rounded-xl border border-cl bg-cl-card p-5">
          <h2 className="text-sm font-semibold text-cl-text">Recent Attempts</h2>
          <div className="mt-3 divide-y divide-cl">
            {quiz.recentAttempts.map((att) => (
              <div
                key={att.id}
                className="flex items-center justify-between py-2.5 text-xs"
              >
                <span className="text-cl-secondary">
                  {new Date(att.submittedAtUtc).toLocaleString()}
                </span>
                <span className="font-semibold text-cl-text">
                  {att.correctAnswers}/{att.totalQuestions} ({Math.round(att.scorePercentage)}%)
                </span>
                <span
                  className={`rounded-full px-2 py-0.5 font-semibold ${
                    att.passed
                      ? 'bg-[#22C55E]/15 text-[#22C55E]'
                      : 'bg-amber-500/15 text-amber-400'
                  }`}
                >
                  {att.passed ? 'Passed' : 'Retry'}
                </span>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
