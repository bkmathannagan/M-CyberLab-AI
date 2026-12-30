import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Building2, Crown, Plus, Trash2, UserPlus, Users } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Card } from '../../../components/ui/Card';
import { LoadingSpinner } from '../../../components/ui/FeedbackStates';
import { extractApiErrorMessage } from '../../../lib/apiClient';
import {
  addOrganizationMember,
  createOrganization,
  fetchMyOrganizations,
  fetchOrganizationDetail,
  removeOrganizationMember,
  updateOrganizationPlan,
} from '../api/organizationsApi';

const PLANS: Array<{ tier: 'Free' | 'Pro' | 'Enterprise'; seats: number; desc: string }> = [
  { tier: 'Free', seats: 5, desc: 'Small study groups (up to 5 seats)' },
  { tier: 'Pro', seats: 25, desc: 'University cohorts & SOC squads (25 seats)' },
  { tier: 'Enterprise', seats: 250, desc: 'Enterprise security academies (250 seats)' },
];

export function OrganizationsPage() {
  const queryClient = useQueryClient();
  const [selectedOrgId, setSelectedOrgId] = useState<string | null>(null);
  const [newOrgName, setNewOrgName] = useState('');
  const [newOrgDomain, setNewOrgDomain] = useState('');
  const [memberEmail, setMemberEmail] = useState('');
  const [memberRole, setMemberRole] = useState<'Member' | 'Manager'>('Member');
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  const listQuery = useQuery({
    queryKey: ['organizations'],
    queryFn: fetchMyOrganizations,
  });

  const activeOrgId = selectedOrgId ?? listQuery.data?.[0]?.id ?? null;

  const detailQuery = useQuery({
    queryKey: ['organization', activeOrgId],
    queryFn: () => fetchOrganizationDetail(activeOrgId!),
    enabled: Boolean(activeOrgId),
  });

  const createMutation = useMutation({
    mutationFn: () =>
      createOrganization({
        name: newOrgName.trim(),
        domain: newOrgDomain.trim() || undefined,
      }),
    onSuccess: (created) => {
      setBanner({ type: 'success', text: `Created workspace "${created.name}".` });
      setNewOrgName('');
      setNewOrgDomain('');
      setSelectedOrgId(created.id);
      queryClient.setQueryData(['organization', created.id], created);
      queryClient.invalidateQueries({ queryKey: ['organizations'] });
    },
    onError: (err) => setBanner({ type: 'error', text: extractApiErrorMessage(err) }),
  });

  const addMemberMutation = useMutation({
    mutationFn: () =>
      addOrganizationMember(activeOrgId!, {
        email: memberEmail.trim(),
        orgRole: memberRole,
      }),
    onSuccess: (updated) => {
      setBanner({ type: 'success', text: `Added ${memberEmail} to ${updated.name}.` });
      setMemberEmail('');
      queryClient.setQueryData(['organization', updated.id], updated);
      queryClient.invalidateQueries({ queryKey: ['organizations'] });
    },
    onError: (err) => setBanner({ type: 'error', text: extractApiErrorMessage(err) }),
  });

  const removeMemberMutation = useMutation({
    mutationFn: (memberUserId: string) => removeOrganizationMember(activeOrgId!, memberUserId),
    onSuccess: (updated) => {
      setBanner({ type: 'success', text: 'Member removed from workspace.' });
      queryClient.setQueryData(['organization', updated.id], updated);
      queryClient.invalidateQueries({ queryKey: ['organizations'] });
    },
    onError: (err) => setBanner({ type: 'error', text: extractApiErrorMessage(err) }),
  });

  const planMutation = useMutation({
    mutationFn: (tier: 'Free' | 'Pro' | 'Enterprise') => updateOrganizationPlan(activeOrgId!, tier),
    onSuccess: (updated) => {
      setBanner({
        type: 'success',
        text: `Updated "${updated.name}" to ${updated.planTier} plan (${updated.maxSeats} seats).`,
      });
      queryClient.setQueryData(['organization', updated.id], updated);
      queryClient.invalidateQueries({ queryKey: ['organizations'] });
    },
    onError: (err) => setBanner({ type: 'error', text: extractApiErrorMessage(err) }),
  });

  const handleCreateOrg = (e: FormEvent) => {
    e.preventDefault();
    if (!newOrgName.trim()) return;
    setBanner(null);
    createMutation.mutate();
  };

  const handleAddMember = (e: FormEvent) => {
    e.preventDefault();
    if (!memberEmail.trim() || !activeOrgId) return;
    setBanner(null);
    addMemberMutation.mutate();
  };

  const org = detailQuery.data;
  const canManageMembers =
    org && ['Owner', 'Manager', 'PlatformAdmin'].includes(org.currentUserOrgRole);
  const canChangePlan = org && ['Owner', 'PlatformAdmin'].includes(org.currentUserOrgRole);

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-3">
        <div className="rounded-xl bg-[#8B5CF6]/15 p-2.5 text-[#8B5CF6]">
          <Building2 className="h-5 w-5" />
        </div>
        <div>
          <h1 className="text-2xl font-bold text-cl-text">Organizations & Teams</h1>
          <p className="text-sm text-cl-secondary">
            Multi-tenant university & SOC workspaces, subscription seat plans, and team XP tracking.
          </p>
        </div>
      </div>

      {banner && (
        <div
          className={`rounded-lg border px-4 py-2.5 text-xs font-medium ${
            banner.type === 'success'
              ? 'border-[#22C55E]/30 bg-[#22C55E]/10 text-[#22C55E]'
              : 'border-red-500/30 bg-red-500/10 text-red-300'
          }`}
        >
          {banner.text}
        </div>
      )}

      {/* Create Organization */}
      <Card>
        <h2 className="mb-3 flex items-center gap-2 text-sm font-bold text-cl-text">
          <Plus className="h-4 w-4 text-[#8B5CF6]" /> Create New Organization Workspace
        </h2>
        <form onSubmit={handleCreateOrg} className="grid gap-3 sm:grid-cols-3">
          <input
            required
            value={newOrgName}
            onChange={(e) => setNewOrgName(e.target.value)}
            placeholder="Organization name (e.g. Anna Univ Cyber Club)"
            className="rounded-lg border border-cl bg-cl-bg px-3 py-2 text-xs text-cl-text"
          />
          <input
            value={newOrgDomain}
            onChange={(e) => setNewOrgDomain(e.target.value)}
            placeholder="Optional domain (e.g. annauniv.edu)"
            className="rounded-lg border border-cl bg-cl-bg px-3 py-2 text-xs text-cl-text"
          />
          <button
            type="submit"
            disabled={createMutation.isPending}
            className="rounded-lg bg-[#8B5CF6] px-4 py-2 text-xs font-semibold text-white hover:bg-[#7C3AED] disabled:opacity-50"
          >
            {createMutation.isPending ? 'Creating...' : 'Create Workspace'}
          </button>
        </form>
      </Card>

      <div className="grid gap-5 lg:grid-cols-12">
        {/* Org Selector */}
        <aside className="space-y-2 lg:col-span-4">
          <p className="text-xs font-semibold uppercase tracking-wider text-cl-secondary">
            Your Workspaces
          </p>
          {listQuery.isLoading ? (
            <LoadingSpinner label="Loading workspaces..." />
          ) : !listQuery.data || listQuery.data.length === 0 ? (
            <Card>
              <p className="text-xs text-cl-secondary">
                No workspaces yet. Create an organization above to invite learners and track team progress.
              </p>
            </Card>
          ) : (
            listQuery.data.map((item) => (
              <button
                key={item.id}
                type="button"
                onClick={() => setSelectedOrgId(item.id)}
                className={`w-full rounded-xl border p-4 text-left transition-colors ${
                  item.id === activeOrgId
                    ? 'border-[#8B5CF6] bg-[#8B5CF6]/10'
                    : 'border-cl bg-cl-card hover:border-[#8B5CF6]/40'
                }`}
              >
                <div className="flex items-center justify-between">
                  <p className="font-bold text-cl-text">{item.name}</p>
                  <span className="rounded-full bg-[#22C55E]/15 px-2 py-0.5 text-[10px] font-bold text-[#22C55E]">
                    {item.planTier}
                  </span>
                </div>
                <p className="mt-1 text-xs text-cl-secondary">
                  {item.activeMembersCount}/{item.maxSeats} seats • Role: {item.currentUserOrgRole}
                </p>
              </button>
            ))
          )}
        </aside>

        {/* Active Org Detail */}
        <section className="space-y-5 lg:col-span-8">
          {detailQuery.isLoading ? (
            <LoadingSpinner label="Loading workspace..." />
          ) : !org ? (
            <Card>
              <p className="py-8 text-center text-xs text-cl-secondary">
                Select or create an organization workspace to manage seats, subscription plans, and team metrics.
              </p>
            </Card>
          ) : (
            <>
              <Card className="space-y-4">
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <h2 className="text-xl font-bold text-cl-text">{org.name}</h2>
                    <p className="text-xs text-cl-secondary">
                      Slug: <code>{org.slug}</code>
                      {org.domain ? ` • Domain: ${org.domain}` : ''}
                    </p>
                  </div>
                  <div className="flex gap-3 text-center">
                    <div className="rounded-lg border border-cl bg-cl-bg px-3 py-1.5">
                      <p className="text-[10px] text-cl-secondary">Team XP</p>
                      <p className="text-sm font-bold text-[#22C55E]">{org.teamTotalPoints}</p>
                    </div>
                    <div className="rounded-lg border border-cl bg-cl-bg px-3 py-1.5">
                      <p className="text-[10px] text-cl-secondary">Seats</p>
                      <p className="text-sm font-bold text-cl-text">
                        {org.activeMembersCount}/{org.maxSeats}
                      </p>
                    </div>
                  </div>
                </div>

                {/* Subscription Plan Selector */}
                <div className="border-t border-cl pt-4">
                  <p className="mb-2 flex items-center gap-1.5 text-xs font-bold text-cl-text">
                    <Crown className="h-3.5 w-3.5 text-amber-400" /> Subscription Plan
                  </p>
                  <div className="grid gap-2 sm:grid-cols-3">
                    {PLANS.map((p) => {
                      const active = org.planTier === p.tier;
                      return (
                        <button
                          key={p.tier}
                          type="button"
                          disabled={!canChangePlan || active || planMutation.isPending}
                          onClick={() => planMutation.mutate(p.tier)}
                          className={`rounded-lg border p-3 text-left text-xs transition-colors ${
                            active
                              ? 'border-[#22C55E] bg-[#22C55E]/10'
                              : 'border-cl bg-cl-bg hover:border-[#8B5CF6] disabled:opacity-50'
                          }`}
                        >
                          <p className="font-bold text-cl-text">
                            {p.tier} {active ? '(Active)' : ''}
                          </p>
                          <p className="mt-0.5 text-[11px] text-cl-secondary">{p.desc}</p>
                        </button>
                      );
                    })}
                  </div>
                </div>
              </Card>

              {/* Invite Member */}
              {canManageMembers && (
                <Card>
                  <h3 className="mb-3 flex items-center gap-2 text-sm font-bold text-cl-text">
                    <UserPlus className="h-4 w-4 text-[#8B5CF6]" /> Add Registered Learner to Team
                  </h3>
                  <form onSubmit={handleAddMember} className="flex flex-col gap-2 sm:flex-row">
                    <input
                      type="email"
                      required
                      value={memberEmail}
                      onChange={(e) => setMemberEmail(e.target.value)}
                      placeholder="learner@cyberlab.ai"
                      className="flex-1 rounded-lg border border-cl bg-cl-bg px-3 py-2 text-xs text-cl-text"
                    />
                    <select
                      value={memberRole}
                      onChange={(e) => setMemberRole(e.target.value as 'Member' | 'Manager')}
                      className="rounded-lg border border-cl bg-cl-bg px-3 py-2 text-xs text-cl-text"
                    >
                      <option value="Member">Member</option>
                      <option value="Manager">Manager</option>
                    </select>
                    <button
                      type="submit"
                      disabled={addMemberMutation.isPending}
                      className="rounded-lg bg-[#8B5CF6] px-4 py-2 text-xs font-semibold text-white hover:bg-[#7C3AED] disabled:opacity-50"
                    >
                      Add Member
                    </button>
                  </form>
                </Card>
              )}

              {/* Team Roster & Progress */}
              <Card>
                <h3 className="mb-3 flex items-center gap-2 text-sm font-bold text-cl-text">
                  <Users className="h-4 w-4 text-[#22C55E]" /> Team Roster & Cybersecurity Progress
                </h3>
                <div className="divide-y divide-cl text-xs">
                  {org.members.map((m) => (
                    <div
                      key={m.userId}
                      className="flex flex-col gap-2 py-3 sm:flex-row sm:items-center sm:justify-between"
                    >
                      <div>
                        <p className="font-semibold text-cl-text">
                          {m.displayName}{' '}
                          <span className="ml-1 rounded bg-[#8B5CF6]/15 px-1.5 py-0.5 text-[10px] text-[#8B5CF6]">
                            {m.orgRole}
                          </span>
                        </p>
                        <p className="text-[11px] text-cl-secondary">
                          {m.email} • {m.completedLabs} labs • {m.passedQuizzes} quizzes •{' '}
                          {m.completedLessons} lessons
                        </p>
                      </div>
                      <div className="flex items-center gap-3">
                        <span className="font-bold text-[#22C55E]">{m.totalPoints} XP</span>
                        {canManageMembers && m.orgRole !== 'Owner' && (
                          <button
                            type="button"
                            onClick={() => removeMemberMutation.mutate(m.userId)}
                            className="rounded p-1 text-red-400 hover:bg-red-500/15"
                            title="Remove member"
                          >
                            <Trash2 className="h-3.5 w-3.5" />
                          </button>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              </Card>
            </>
          )}
        </section>
      </div>
    </div>
  );
}
