import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Activity,
  BookOpen,
  Bot,
  ClipboardCheck,
  Search,
  ShieldAlert,
  Terminal,
  UserCheck,
  Users,
  UserX,
} from 'lucide-react';
import { useState } from 'react';
import { useAuth } from '../../../app/providers/AuthProvider';
import { useI18n } from '../../../app/providers/I18nProvider';
import { Card } from '../../../components/ui/Card';
import { ErrorState, LoadingSpinner } from '../../../components/ui/FeedbackStates';
import { extractApiErrorMessage } from '../../../lib/apiClient';
import {
  fetchAdminOverview,
  fetchAdminUsers,
  updateAdminUserRoles,
  updateAdminUserStatus,
  type AdminUserItem,
} from '../api/adminApi';

const ALL_ROLES = [
  'SuperAdmin',
  'Admin',
  'Instructor',
  'Student',
  'Professional',
  'PublicUser',
] as const;

export function AdminPage() {
  const { t } = useI18n();
  const { user: currentUser, hasAnyRole } = useAuth();
  const isSuperAdmin = hasAnyRole(['SuperAdmin']);
  const queryClient = useQueryClient();

  const [search, setSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState<string>('All');
  const [editingUserId, setEditingUserId] = useState<string | null>(null);
  const [draftRoles, setDraftRoles] = useState<string[]>([]);
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  const overviewQuery = useQuery({
    queryKey: ['admin-overview'],
    queryFn: fetchAdminOverview,
  });

  const usersQuery = useQuery({
    queryKey: ['admin-users', search, roleFilter],
    queryFn: () =>
      fetchAdminUsers({
        search: search.trim() || undefined,
        role: roleFilter === 'All' ? undefined : roleFilter,
      }),
  });

  const statusMutation = useMutation({
    mutationFn: ({ userId, isActive }: { userId: string; isActive: boolean }) =>
      updateAdminUserStatus(userId, isActive),
    onSuccess: (updated) => {
      setFeedback({
        type: 'success',
        text: `${updated.email} is now ${updated.isActive ? 'Active' : 'Deactivated'}.`,
      });
      queryClient.invalidateQueries({ queryKey: ['admin-users'] });
      queryClient.invalidateQueries({ queryKey: ['admin-overview'] });
    },
    onError: (err) => setFeedback({ type: 'error', text: extractApiErrorMessage(err) }),
  });

  const rolesMutation = useMutation({
    mutationFn: ({ userId, roles }: { userId: string; roles: string[] }) =>
      updateAdminUserRoles(userId, roles),
    onSuccess: (updated) => {
      setEditingUserId(null);
      setFeedback({
        type: 'success',
        text: `Updated roles for ${updated.email} to ${updated.roles.join(', ')}.`,
      });
      queryClient.invalidateQueries({ queryKey: ['admin-users'] });
      queryClient.invalidateQueries({ queryKey: ['admin-overview'] });
    },
    onError: (err) => setFeedback({ type: 'error', text: extractApiErrorMessage(err) }),
  });

  const startEditingRoles = (u: AdminUserItem) => {
    setEditingUserId(u.id);
    setDraftRoles([...u.roles]);
  };

  const toggleDraftRole = (role: string) => {
    setDraftRoles((prev) =>
      prev.includes(role) ? prev.filter((r) => r !== role) : [...prev, role],
    );
  };

  if (overviewQuery.isLoading) {
    return <LoadingSpinner label={t.common.loading} />;
  }

  if (overviewQuery.isError || !overviewQuery.data) {
    return (
      <ErrorState
        title={t.admin.title}
        message={extractApiErrorMessage(overviewQuery.error, t.admin.accessDenied)}
        onRetry={() => void overviewQuery.refetch()}
        retryLabel={t.common.retry}
      />
    );
  }

  const ov = overviewQuery.data;

  const statCards = [
    {
      label: 'Users (Active / Total)',
      value: `${ov.activeUsers} / ${ov.totalUsers}`,
      icon: Users,
      accent: 'text-[#8B5CF6]',
    },
    {
      label: 'Courses (Published)',
      value: `${ov.publishedCourses} / ${ov.totalCourses}`,
      icon: BookOpen,
      accent: 'text-sky-400',
    },
    {
      label: 'Quizzes & Attempts',
      value: `${ov.totalQuizzes} (${ov.totalQuizAttempts} runs)`,
      icon: ClipboardCheck,
      accent: 'text-[#22C55E]',
    },
    {
      label: 'Practice Labs (Completed)',
      value: `${ov.totalPracticeLabs} (${ov.completedLabSessions} done)`,
      icon: Terminal,
      accent: 'text-amber-400',
    },
    {
      label: 'AI Tutor Sessions',
      value: `${ov.totalTutorConversations}`,
      icon: Bot,
      accent: 'text-fuchsia-400',
    },
  ];

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-3">
        <div className="rounded-xl bg-[#8B5CF6]/15 p-2.5 text-[#8B5CF6]">
          <ShieldAlert className="h-5 w-5" />
        </div>
        <div>
          <h1 className="text-2xl font-bold text-cl-text">{t.admin.title}</h1>
          <p className="text-sm text-cl-secondary">
            Live platform metrics, role-based user governance, and security audit trail.
          </p>
        </div>
      </div>

      {feedback && (
        <div
          className={`rounded-lg border px-4 py-2.5 text-xs font-medium ${
            feedback.type === 'success'
              ? 'border-[#22C55E]/30 bg-[#22C55E]/10 text-[#22C55E]'
              : 'border-red-500/30 bg-red-500/10 text-red-300'
          }`}
        >
          {feedback.text}
        </div>
      )}

      {/* Platform KPI Cards */}
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
        {statCards.map(({ label, value, icon: Icon, accent }) => (
          <Card key={label} className="space-y-2">
            <div className="flex items-center justify-between">
              <span className="text-xs text-cl-secondary">{label}</span>
              <Icon className={`h-4 w-4 ${accent}`} />
            </div>
            <p className="text-xl font-bold text-cl-text">{value}</p>
          </Card>
        ))}
      </div>

      {/* Role Distribution */}
      <Card>
        <h2 className="text-sm font-semibold text-cl-text">Role Distribution</h2>
        <div className="mt-3 flex flex-wrap gap-2">
          {ov.roleDistribution.map((rc) => (
            <span
              key={rc.role}
              className="inline-flex items-center gap-2 rounded-full border border-cl bg-cl-bg px-3 py-1 text-xs"
            >
              <span className="font-semibold text-cl-text">{rc.role}</span>
              <span className="rounded-full bg-[#8B5CF6]/20 px-2 py-0.5 text-[11px] font-bold text-[#8B5CF6]">
                {rc.userCount}
              </span>
            </span>
          ))}
        </div>
      </Card>

      {/* User Management */}
      <Card className="space-y-4">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h2 className="text-base font-bold text-cl-text">User Directory & Role Management</h2>
            <p className="text-xs text-cl-secondary">
              Deactivating a user immediately revokes their active refresh tokens.
            </p>
          </div>
          <div className="flex flex-wrap gap-2">
            <div className="relative">
              <Search className="pointer-events-none absolute left-2.5 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-cl-secondary" />
              <input
                type="text"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="Search users..."
                className="rounded-lg border border-cl bg-cl-bg py-1.5 pl-8 pr-3 text-xs text-cl-text focus:border-[#8B5CF6] focus:outline-none"
              />
            </div>
            <select
              aria-label="Filter by role"
              value={roleFilter}
              onChange={(e) => setRoleFilter(e.target.value)}
              className="rounded-lg border border-cl bg-cl-bg px-2.5 py-1.5 text-xs text-cl-text focus:border-[#8B5CF6] focus:outline-none"
            >
              <option value="All">All Roles</option>
              {ALL_ROLES.map((r) => (
                <option key={r} value={r}>
                  {r}
                </option>
              ))}
            </select>
          </div>
        </div>

        {usersQuery.isLoading ? (
          <LoadingSpinner label="Loading users..." />
        ) : !usersQuery.data || usersQuery.data.length === 0 ? (
          <p className="py-6 text-center text-xs text-cl-secondary">No matching users found.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="border-b border-cl text-[11px] uppercase text-cl-secondary">
                <tr>
                  <th className="py-2.5 pr-4">User</th>
                  <th className="py-2.5 pr-4">Status</th>
                  <th className="py-2.5 pr-4">Roles</th>
                  <th className="py-2.5 pr-4">Last Login</th>
                  <th className="py-2.5 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-cl">
                {usersQuery.data.map((u) => {
                  const isSelf = currentUser?.id === u.id;
                  const isEditing = editingUserId === u.id;

                  return (
                    <tr key={u.id}>
                      <td className="py-3 pr-4">
                        <p className="font-semibold text-cl-text">{u.displayName}</p>
                        <p className="text-[11px] text-cl-secondary">{u.email}</p>
                      </td>
                      <td className="py-3 pr-4">
                        <span
                          className={`inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[11px] font-semibold ${
                            u.isActive
                              ? 'bg-[#22C55E]/15 text-[#22C55E]'
                              : 'bg-red-500/15 text-red-400'
                          }`}
                        >
                          {u.isActive ? 'Active' : 'Inactive'}
                        </span>
                      </td>
                      <td className="py-3 pr-4">
                        {isEditing ? (
                          <div className="flex flex-wrap gap-1.5">
                            {ALL_ROLES.map((r) => {
                              const disabled = r === 'SuperAdmin' && !isSuperAdmin;
                              const checked = draftRoles.includes(r);
                              return (
                                <label
                                  key={r}
                                  className={`inline-flex cursor-pointer items-center gap-1 rounded border px-2 py-0.5 text-[11px] ${
                                    checked
                                      ? 'border-[#8B5CF6] bg-[#8B5CF6]/15 text-cl-text'
                                      : 'border-cl bg-cl-bg text-cl-secondary'
                                  } ${disabled ? 'opacity-40' : ''}`}
                                >
                                  <input
                                    type="checkbox"
                                    disabled={disabled}
                                    checked={checked}
                                    onChange={() => toggleDraftRole(r)}
                                    className="h-3 w-3"
                                  />
                                  {r}
                                </label>
                              );
                            })}
                          </div>
                        ) : (
                          <div className="flex flex-wrap gap-1">
                            {u.roles.map((r) => (
                              <span
                                key={r}
                                className="rounded-full bg-[#8B5CF6]/15 px-2 py-0.5 text-[10px] font-semibold text-[#8B5CF6]"
                              >
                                {r}
                              </span>
                            ))}
                          </div>
                        )}
                      </td>
                      <td className="py-3 pr-4 text-cl-secondary">
                        {u.lastLoginAtUtc
                          ? new Date(u.lastLoginAtUtc).toLocaleDateString()
                          : 'Never'}
                      </td>
                      <td className="py-3 text-right">
                        <div className="inline-flex items-center gap-1.5">
                          {isEditing ? (
                            <>
                              <button
                                type="button"
                                disabled={draftRoles.length === 0 || rolesMutation.isPending}
                                onClick={() =>
                                  rolesMutation.mutate({ userId: u.id, roles: draftRoles })
                                }
                                className="rounded bg-[#22C55E] px-2.5 py-1 text-[11px] font-semibold text-white hover:bg-[#16A34A] disabled:opacity-50"
                              >
                                Save
                              </button>
                              <button
                                type="button"
                                onClick={() => setEditingUserId(null)}
                                className="rounded border border-cl px-2.5 py-1 text-[11px] text-cl-secondary hover:text-cl-text"
                              >
                                Cancel
                              </button>
                            </>
                          ) : (
                            <button
                              type="button"
                              onClick={() => startEditingRoles(u)}
                              className="rounded border border-cl px-2.5 py-1 text-[11px] font-medium text-cl-text hover:border-[#8B5CF6]"
                            >
                              Roles
                            </button>
                          )}

                          <button
                            type="button"
                            disabled={isSelf || statusMutation.isPending}
                            onClick={() =>
                              statusMutation.mutate({ userId: u.id, isActive: !u.isActive })
                            }
                            title={
                              isSelf
                                ? 'Cannot deactivate your own account'
                                : u.isActive
                                  ? 'Deactivate user'
                                  : 'Activate user'
                            }
                            className={`inline-flex items-center gap-1 rounded px-2.5 py-1 text-[11px] font-semibold disabled:opacity-40 ${
                              u.isActive
                                ? 'bg-red-500/15 text-red-400 hover:bg-red-500/25'
                                : 'bg-[#22C55E]/15 text-[#22C55E] hover:bg-[#22C55E]/25'
                            }`}
                          >
                            {u.isActive ? (
                              <>
                                <UserX className="h-3 w-3" /> Disable
                              </>
                            ) : (
                              <>
                                <UserCheck className="h-3 w-3" /> Enable
                              </>
                            )}
                          </button>
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </Card>

      {/* Recent Admin Audit Log */}
      <Card>
        <div className="mb-3 flex items-center gap-2">
          <Activity className="h-4 w-4 text-[#8B5CF6]" />
          <h2 className="text-base font-bold text-cl-text">Security Audit Log</h2>
        </div>
        {ov.recentAuditLogs.length === 0 ? (
          <p className="py-4 text-xs text-cl-secondary">
            No administrative actions recorded yet. Role and account status changes are automatically
            logged here.
          </p>
        ) : (
          <div className="divide-y divide-cl text-xs">
            {ov.recentAuditLogs.map((log) => (
              <div
                key={log.id}
                className="flex flex-col gap-1 py-2.5 sm:flex-row sm:items-center sm:justify-between"
              >
                <div>
                  <span className="mr-2 rounded bg-[#8B5CF6]/15 px-1.5 py-0.5 font-mono text-[10px] font-semibold text-[#8B5CF6]">
                    {log.action}
                  </span>
                  <span className="text-cl-text">{log.summary}</span>
                </div>
                <span className="text-[11px] text-cl-secondary">
                  by {log.actorEmail} • {new Date(log.occurredAtUtc).toLocaleString()}
                </span>
              </div>
            ))}
          </div>
        )}
      </Card>
    </div>
  );
}
