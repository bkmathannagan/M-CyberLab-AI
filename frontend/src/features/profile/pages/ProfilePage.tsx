import { useEffect, useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CheckCircle2, ShieldCheck } from 'lucide-react';
import { useAuth } from '../../../app/providers/AuthProvider';
import { useI18n } from '../../../app/providers/I18nProvider';
import { Button } from '../../../components/ui/Button';
import { Card } from '../../../components/ui/Card';
import { ErrorState, LoadingSpinner } from '../../../components/ui/FeedbackStates';
import { Input } from '../../../components/ui/Input';
import { extractApiErrorMessage } from '../../../lib/apiClient';
import { fetchUserProfile, updateUserProfile } from '../api/profileApi';

export function ProfilePage() {
  const { t } = useI18n();
  const { updateUserSummary } = useAuth();
  const queryClient = useQueryClient();

  const { data, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['profile'],
    queryFn: fetchUserProfile,
  });

  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [bio, setBio] = useState('');
  const [organization, setOrganization] = useState('');
  const [jobTitle, setJobTitle] = useState('');
  const [countryCode, setCountryCode] = useState('');
  const [avatarUrl, setAvatarUrl] = useState('');
  const [savedNotice, setSavedNotice] = useState(false);

  useEffect(() => {
    if (data) {
      setFirstName(data.firstName);
      setLastName(data.lastName);
      setDisplayName(data.displayName ?? '');
      setBio(data.bio ?? '');
      setOrganization(data.organization ?? '');
      setJobTitle(data.jobTitle ?? '');
      setCountryCode(data.countryCode ?? '');
      setAvatarUrl(data.avatarUrl ?? '');
    }
  }, [data]);

  const updateMutation = useMutation({
    mutationFn: () =>
      updateUserProfile({
        firstName: firstName.trim(),
        lastName: lastName.trim(),
        displayName: displayName.trim() || undefined,
        bio: bio.trim() || undefined,
        organization: organization.trim() || undefined,
        jobTitle: jobTitle.trim() || undefined,
        countryCode: countryCode.trim() ? countryCode.trim().toUpperCase() : undefined,
        avatarUrl: avatarUrl.trim() || undefined,
      }),
    onSuccess: (updated) => {
      setSavedNotice(true);
      updateUserSummary({
        firstName: updated.firstName,
        lastName: updated.lastName,
        displayName: updated.displayName,
      });
      void queryClient.invalidateQueries({ queryKey: ['profile'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard'] });
    },
  });

  function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setSavedNotice(false);
    updateMutation.mutate();
  }

  if (isLoading) {
    return <LoadingSpinner label={t.common.loading} />;
  }

  if (isError || !data) {
    return (
      <ErrorState
        title={t.profile.title}
        message={extractApiErrorMessage(error, 'Unable to load profile.')}
        onRetry={() => void refetch()}
        retryLabel={t.common.retry}
      />
    );
  }

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-cl-text">{t.profile.title}</h1>
        <p className="mt-1 text-sm text-cl-secondary">{t.profile.subtitle}</p>
      </div>

      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="space-y-4">
          <div className="flex items-center gap-2">
            <ShieldCheck className="h-5 w-5 text-[#22C55E]" />
            <h2 className="text-base font-bold text-cl-text">{t.profile.accountInfo}</h2>
          </div>

          <div className="space-y-3 text-sm">
            <div>
              <p className="text-xs text-cl-secondary">{t.auth.email}</p>
              <p className="font-medium text-cl-text">{data.email}</p>
            </div>

            <div>
              <p className="text-xs text-cl-secondary">{t.profile.emailStatus}</p>
              <span
                className={`mt-1 inline-block rounded-full px-2.5 py-0.5 text-xs font-semibold ${
                  data.emailConfirmed
                    ? 'bg-[#22C55E]/15 text-[#22C55E]'
                    : 'bg-amber-500/15 text-amber-400'
                }`}
              >
                {data.emailConfirmed ? t.profile.verified : t.profile.unverified}
              </span>
            </div>

            <div>
              <p className="text-xs text-cl-secondary">{t.profile.roles}</p>
              <div className="mt-1.5 flex flex-wrap gap-1.5">
                {data.roles.map((role) => (
                  <span
                    key={role}
                    className="rounded-full bg-[#8B5CF6]/15 px-2.5 py-0.5 text-xs font-semibold text-[#8B5CF6]"
                  >
                    {role}
                  </span>
                ))}
              </div>
            </div>
          </div>
        </Card>

        <Card className="lg:col-span-2">
          {savedNotice && (
            <div
              role="status"
              className="mb-4 flex items-center gap-2 rounded-lg border border-[#22C55E]/30 bg-[#22C55E]/10 px-3.5 py-2.5 text-xs font-medium text-[#22C55E]"
            >
              <CheckCircle2 className="h-4 w-4" />
              <span>{t.profile.savedSuccess}</span>
            </div>
          )}

          {updateMutation.isError && (
            <div
              role="alert"
              className="mb-4 rounded-lg border border-red-500/30 bg-red-500/10 px-3.5 py-2.5 text-xs text-red-400"
            >
              {extractApiErrorMessage(updateMutation.error, 'Unable to update profile.')}
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-4">
            <div className="grid gap-4 sm:grid-cols-2">
              <Input
                label={t.auth.firstName}
                name="firstName"
                required
                value={firstName}
                onChange={(e) => setFirstName(e.target.value)}
              />
              <Input
                label={t.auth.lastName}
                name="lastName"
                required
                value={lastName}
                onChange={(e) => setLastName(e.target.value)}
              />
            </div>

            <Input
              label={t.auth.displayName}
              name="displayName"
              value={displayName}
              onChange={(e) => setDisplayName(e.target.value)}
            />

            <div className="space-y-1.5">
              <label htmlFor="bio" className="block text-sm font-medium text-cl-text">
                {t.profile.bio}
              </label>
              <textarea
                id="bio"
                rows={3}
                maxLength={1000}
                value={bio}
                onChange={(e) => setBio(e.target.value)}
                className="w-full rounded-lg border border-cl bg-cl-bg px-3.5 py-2.5 text-sm text-cl-text focus:outline-none focus:ring-2 focus:ring-[#8B5CF6]"
              />
            </div>

            <div className="grid gap-4 sm:grid-cols-2">
              <Input
                label={t.profile.organization}
                name="organization"
                value={organization}
                onChange={(e) => setOrganization(e.target.value)}
              />
              <Input
                label={t.profile.jobTitle}
                name="jobTitle"
                value={jobTitle}
                onChange={(e) => setJobTitle(e.target.value)}
              />
            </div>

            <div className="grid gap-4 sm:grid-cols-2">
              <Input
                label={t.profile.countryCode}
                name="countryCode"
                maxLength={2}
                value={countryCode}
                onChange={(e) => setCountryCode(e.target.value)}
                placeholder="IN"
              />
              <Input
                label={t.profile.avatarUrl}
                name="avatarUrl"
                type="url"
                value={avatarUrl}
                onChange={(e) => setAvatarUrl(e.target.value)}
                placeholder="https://..."
              />
            </div>

            <div className="flex justify-end pt-2">
              <Button type="submit" isLoading={updateMutation.isPending}>
                {updateMutation.isPending ? t.profile.saving : t.profile.saveChanges}
              </Button>
            </div>
          </form>
        </Card>
      </div>
    </div>
  );
}
