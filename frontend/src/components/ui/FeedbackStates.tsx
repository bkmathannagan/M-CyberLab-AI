import { AlertTriangle, Inbox } from 'lucide-react';
import type { ReactNode } from 'react';
import { Button } from './Button';

export function LoadingSpinner({ label = 'Loading...' }: { label?: string }) {
  return (
    <div className="flex flex-col items-center justify-center gap-3 py-12 text-cl-secondary" role="status">
      <div className="h-9 w-9 animate-spin rounded-full border-3 border-[#8B5CF6]/30 border-t-[#8B5CF6]" />
      <span className="text-sm">{label}</span>
    </div>
  );
}

export function SkeletonCard({ className = 'h-32' }: { className?: string }) {
  return (
    <div
      aria-hidden="true"
      className={`animate-pulse rounded-xl border border-cl bg-cl-card/80 p-5 ${className}`}
    />
  );
}

export function ErrorState({
  title,
  message,
  onRetry,
  retryLabel = 'Try Again',
}: {
  title: string;
  message: string;
  onRetry?: () => void;
  retryLabel?: string;
}) {
  return (
    <div
      role="alert"
      className="flex flex-col items-center justify-center gap-3 rounded-xl border border-red-500/30 bg-red-500/10 p-6 text-center"
    >
      <div className="rounded-full bg-red-500/15 p-3 text-red-400">
        <AlertTriangle className="h-6 w-6" />
      </div>
      <h3 className="text-base font-semibold text-cl-text">{title}</h3>
      <p className="max-w-md text-sm text-cl-secondary">{message}</p>
      {onRetry && (
        <Button variant="secondary" size="sm" onClick={onRetry}>
          {retryLabel}
        </Button>
      )}
    </div>
  );
}

export function EmptyState({
  title,
  description,
  icon,
}: {
  title: string;
  description: string;
  icon?: ReactNode;
}) {
  return (
    <div className="flex flex-col items-center justify-center gap-2 rounded-xl border border-dashed border-cl bg-cl-bg/40 px-5 py-8 text-center">
      <div className="rounded-full bg-[#8B5CF6]/10 p-2.5 text-[#8B5CF6]">
        {icon ?? <Inbox className="h-5 w-5" />}
      </div>
      <p className="text-sm font-semibold text-cl-text">{title}</p>
      <p className="max-w-sm text-xs text-cl-secondary">{description}</p>
    </div>
  );
}
