import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Award, Bell, CheckCheck, CheckCircle2, Medal, SearchCheck, Trophy } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Card } from '../../../components/ui/Card';
import { ErrorState, LoadingSpinner } from '../../../components/ui/FeedbackStates';
import { extractApiErrorMessage } from '../../../lib/apiClient';
import {
  fetchAchievementsSummary,
  fetchNotifications,
  markAllNotificationsRead,
  verifyCertificateCode,
  type CertificateVerificationResult,
} from '../api/achievementsApi';

export function AchievementsPage() {
  const queryClient = useQueryClient();
  const [verifyCode, setVerifyCode] = useState('');
  const [verifiedCert, setVerifiedCert] = useState<CertificateVerificationResult | null>(null);
  const [verifyError, setVerifyError] = useState<string | null>(null);

  const summaryQuery = useQuery({
    queryKey: ['achievements'],
    queryFn: fetchAchievementsSummary,
  });

  const notificationsQuery = useQuery({
    queryKey: ['notifications'],
    queryFn: fetchNotifications,
  });

  const markAllMutation = useMutation({
    mutationFn: markAllNotificationsRead,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['notifications'] });
      queryClient.invalidateQueries({ queryKey: ['achievements'] });
    },
  });

  const handleVerify = async (e: FormEvent) => {
    e.preventDefault();
    if (!verifyCode.trim()) return;
    setVerifyError(null);
    setVerifiedCert(null);
    try {
      const res = await verifyCertificateCode(verifyCode);
      setVerifiedCert(res);
    } catch (err) {
      setVerifyError(extractApiErrorMessage(err));
    }
  };

  if (summaryQuery.isLoading) {
    return <LoadingSpinner label="Loading achievements..." />;
  }

  if (summaryQuery.isError || !summaryQuery.data) {
    return (
      <ErrorState
        title="Achievements"
        message={extractApiErrorMessage(summaryQuery.error)}
        onRetry={() => void summaryQuery.refetch()}
        retryLabel="Retry"
      />
    );
  }

  const data = summaryQuery.data;

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-3">
          <div className="rounded-xl bg-[#22C55E]/15 p-2.5 text-[#22C55E]">
            <Trophy className="h-5 w-5" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-cl-text">Achievements & Certificates</h1>
            <p className="text-sm text-cl-secondary">
              Skill badges, verifiable completion certificates, leaderboard, and notifications.
            </p>
          </div>
        </div>
        <div className="inline-flex items-center gap-2 rounded-xl border border-[#22C55E]/30 bg-[#22C55E]/10 px-4 py-2 text-sm font-bold text-[#22C55E]">
          <Award className="h-4 w-4" /> {data.totalPoints} XP • {data.earnedBadgesCount}/{data.totalBadgesCount} Badges
        </div>
      </div>

      {/* Badges */}
      <Card>
        <h2 className="mb-3 flex items-center gap-2 text-base font-bold text-cl-text">
          <Medal className="h-4 w-4 text-[#8B5CF6]" /> Skill Badges
        </h2>
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
          {data.badges.map((b) => (
            <div
              key={b.code}
              className={`rounded-xl border p-4 ${
                b.earned
                  ? 'border-[#22C55E]/40 bg-[#22C55E]/10'
                  : 'border-cl bg-cl-bg opacity-75'
              }`}
            >
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-cl-text">{b.name}</span>
                {b.earned && <CheckCircle2 className="h-4 w-4 text-[#22C55E]" />}
              </div>
              <p className="mt-1 text-[11px] text-cl-secondary">{b.description}</p>
              <p className="mt-2 text-[11px] font-semibold text-[#8B5CF6]">
                {b.currentProgress}/{b.targetProgress}
              </p>
            </div>
          ))}
        </div>
      </Card>

      {/* Certificates + Verification */}
      <div className="grid gap-5 lg:grid-cols-12">
        <Card className="lg:col-span-7">
          <h2 className="mb-3 flex items-center gap-2 text-base font-bold text-cl-text">
            <Award className="h-4 w-4 text-[#22C55E]" /> Earned Certificates ({data.certificates.length})
          </h2>
          {data.certificates.length === 0 ? (
            <p className="py-6 text-xs text-cl-secondary">
              Complete any Course or Virtual Practice Lab (100%) to automatically receive a
              verifiable CyberLab AI certificate.
            </p>
          ) : (
            <div className="space-y-3">
              {data.certificates.map((cert) => (
                <div
                  key={cert.id}
                  className="rounded-xl border border-[#8B5CF6]/30 bg-cl-bg p-4"
                >
                  <p className="text-sm font-bold text-cl-text">{cert.title}</p>
                  <p className="mt-0.5 text-xs text-cl-secondary">
                    Awarded to <strong>{cert.recipientName}</strong> on{' '}
                    {new Date(cert.issuedAtUtc).toLocaleDateString()}
                  </p>
                  <p className="mt-2 inline-block rounded bg-[#8B5CF6]/15 px-2 py-0.5 font-mono text-[11px] font-semibold text-[#8B5CF6]">
                    ID: {cert.verificationCode}
                  </p>
                </div>
              ))}
            </div>
          )}
        </Card>

        <Card className="lg:col-span-5">
          <h2 className="mb-3 flex items-center gap-2 text-base font-bold text-cl-text">
            <SearchCheck className="h-4 w-4 text-[#8B5CF6]" /> Verify a Certificate
          </h2>
          <form onSubmit={handleVerify} className="flex gap-2">
            <input
              value={verifyCode}
              onChange={(e) => setVerifyCode(e.target.value)}
              placeholder="CLAB-2026-XXXXXXXX"
              className="flex-1 rounded-lg border border-cl bg-cl-bg px-3 py-2 font-mono text-xs text-cl-text"
            />
            <button
              type="submit"
              className="rounded-lg bg-[#8B5CF6] px-4 py-2 text-xs font-semibold text-white hover:bg-[#7C3AED]"
            >
              Verify
            </button>
          </form>
          {verifiedCert && (
            <div className="mt-3 rounded-lg border border-[#22C55E]/40 bg-[#22C55E]/10 p-3 text-xs">
              <p className="font-bold text-[#22C55E]">Valid CyberLab AI Certificate</p>
              <p className="mt-1 text-cl-text">{verifiedCert.title}</p>
              <p className="text-cl-secondary">
                Recipient: {verifiedCert.recipientName} • Issued{' '}
                {new Date(verifiedCert.issuedAtUtc).toLocaleDateString()}
              </p>
            </div>
          )}
          {verifyError && <p className="mt-3 text-xs text-red-400">{verifyError}</p>}
        </Card>
      </div>

      {/* Leaderboard + Notifications */}
      <div className="grid gap-5 lg:grid-cols-12">
        <Card className="lg:col-span-6">
          <h2 className="mb-3 flex items-center gap-2 text-base font-bold text-cl-text">
            <Trophy className="h-4 w-4 text-amber-400" /> Top Learners Leaderboard
          </h2>
          {data.leaderboard.length === 0 ? (
            <p className="py-4 text-xs text-cl-secondary">No scores recorded yet.</p>
          ) : (
            <div className="divide-y divide-cl text-xs">
              {data.leaderboard.map((row) => (
                <div key={`${row.rank}-${row.displayName}`} className="flex items-center justify-between py-2.5">
                  <div className="flex items-center gap-3">
                    <span className="flex h-6 w-6 items-center justify-center rounded-full bg-[#8B5CF6]/15 font-bold text-[#8B5CF6]">
                      {row.rank}
                    </span>
                    <div>
                      <p className="font-semibold text-cl-text">{row.displayName}</p>
                      <p className="text-[11px] text-cl-secondary">
                        {row.completedLabs} labs • {row.passedQuizzes} quizzes • {row.completedLessons} lessons
                      </p>
                    </div>
                  </div>
                  <span className="font-bold text-[#22C55E]">{row.totalPoints} XP</span>
                </div>
              ))}
            </div>
          )}
        </Card>

        <Card className="lg:col-span-6">
          <div className="mb-3 flex items-center justify-between">
            <h2 className="flex items-center gap-2 text-base font-bold text-cl-text">
              <Bell className="h-4 w-4 text-[#8B5CF6]" /> Notifications
              {data.unreadNotificationsCount > 0 && (
                <span className="rounded-full bg-[#8B5CF6] px-2 py-0.5 text-[10px] font-bold text-white">
                  {data.unreadNotificationsCount}
                </span>
              )}
            </h2>
            {data.unreadNotificationsCount > 0 && (
              <button
                type="button"
                onClick={() => markAllMutation.mutate()}
                className="inline-flex items-center gap-1 text-xs font-semibold text-[#8B5CF6] hover:underline"
              >
                <CheckCheck className="h-3.5 w-3.5" /> Mark all read
              </button>
            )}
          </div>
          {notificationsQuery.isLoading ? (
            <LoadingSpinner label="Loading notifications..." />
          ) : !notificationsQuery.data || notificationsQuery.data.length === 0 ? (
            <p className="py-4 text-xs text-cl-secondary">You're all caught up!</p>
          ) : (
            <div className="divide-y divide-cl text-xs">
              {notificationsQuery.data.map((n) => (
                <div key={n.id} className={`py-2.5 ${n.isRead ? 'opacity-65' : ''}`}>
                  <div className="flex items-center justify-between">
                    <p className="font-semibold text-cl-text">{n.title}</p>
                    <span className="text-[10px] text-cl-secondary">
                      {new Date(n.createdAtUtc).toLocaleDateString()}
                    </span>
                  </div>
                  <p className="mt-0.5 text-cl-secondary">{n.message}</p>
                </div>
              ))}
            </div>
          )}
        </Card>
      </div>
    </div>
  );
}
