import { useQuery } from '@tanstack/react-query';
import { ShieldAlert } from 'lucide-react';
import { useI18n } from '../../../app/providers/I18nProvider';
import { Card } from '../../../components/ui/Card';
import { ErrorState, LoadingSpinner } from '../../../components/ui/FeedbackStates';
import { apiClient, extractApiErrorMessage } from '../../../lib/apiClient';

interface AdminStatusResponse {
  status: string;
  scope: string;
  timestampUtc: string;
}

export function AdminPage() {
  const { t } = useI18n();

  const { data, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['admin-status'],
    queryFn: async () => {
      const res = await apiClient.get<AdminStatusResponse>('/v1/admin/status');
      return res.data;
    },
  });

  if (isLoading) {
    return <LoadingSpinner label={t.common.loading} />;
  }

  if (isError || !data) {
    return (
      <ErrorState
        title={t.admin.title}
        message={extractApiErrorMessage(error, t.admin.accessDenied)}
        onRetry={() => void refetch()}
        retryLabel={t.common.retry}
      />
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-3">
        <div className="rounded-lg bg-[#8B5CF6]/15 p-2.5 text-[#8B5CF6]">
          <ShieldAlert className="h-5 w-5" />
        </div>
        <div>
          <h1 className="text-2xl font-bold text-cl-text">{t.admin.title}</h1>
          <p className="text-sm text-cl-secondary">{t.admin.subtitle}</p>
        </div>
      </div>

      <Card className="grid gap-4 sm:grid-cols-3">
        <div>
          <p className="text-xs text-cl-secondary">{t.admin.statusLabel}</p>
          <p className="mt-1 text-lg font-bold text-[#22C55E]">{data.status}</p>
        </div>
        <div>
          <p className="text-xs text-cl-secondary">{t.admin.scopeLabel}</p>
          <p className="mt-1 text-lg font-bold text-cl-text">{data.scope}</p>
        </div>
        <div>
          <p className="text-xs text-cl-secondary">{t.admin.checkedAt}</p>
          <p className="mt-1 text-sm font-medium text-cl-text">
            {new Date(data.timestampUtc).toLocaleString()}
          </p>
        </div>
      </Card>
    </div>
  );
}
